import { delay, http as rede, HttpResponse } from 'msw';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { ErroDaApi } from '@/shared/model/erroDaApi';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import {
  aoPerderSessao,
  encerrarSessao,
  http,
  iniciarSessao,
  renovarSessao,
  TEXTO_SEM_CONEXAO,
  tokenDaSessao,
  totaisDaLista,
} from './http';

usarServidorDeTeste();

afterEach(() => {
  encerrarSessao();
});

/** Rota que só aceita o token "novo" e uma renovação que entrega esse token, contando as chamadas. */
function simularTokenVencido() {
  const renovacoes = { total: 0 };
  servidor.use(
    rede.get('/api/recurso/:id', ({ request, params }) =>
      request.headers.get('Authorization') === 'Bearer novo'
        ? HttpResponse.json({ id: params.id })
        : HttpResponse.json({ title: 'Sessão ausente ou expirada.', status: 401 }, { status: 401 }),
    ),
    rede.post('/api/auth/refresh', async () => {
      renovacoes.total += 1;
      await delay(20);
      return HttpResponse.json({ access_token: 'novo', expira_em: '2026-12-17T14:47:05.000Z' });
    }),
  );
  return renovacoes;
}

describe('http', () => {
  it('envia o access token no header Authorization', async () => {
    let autorizacao: string | null = null;
    servidor.use(
      rede.get('/api/auth/me', ({ request }) => {
        autorizacao = request.headers.get('Authorization');
        return HttpResponse.json({ ok: true });
      }),
    );
    iniciarSessao({ access_token: 'abc' });

    await expect(http.get('/auth/me')).resolves.toEqual({ ok: true });
    expect(autorizacao).toBe('Bearer abc');
  });

  it('não envia token nas rotas públicas', async () => {
    let autorizacao: string | null = 'não lido';
    servidor.use(
      rede.post('/api/auth/login', ({ request }) => {
        autorizacao = request.headers.get('Authorization');
        return HttpResponse.json({ access_token: 'x' });
      }),
    );
    iniciarSessao({ access_token: 'abc' });

    await http.post('/auth/login', { email: 'a@b.com' }, { autenticada: false });
    expect(autorizacao).toBeNull();
  });

  it('envia o corpo em JSON', async () => {
    let corpo: unknown = null;
    servidor.use(
      rede.post('/api/eco', async ({ request }) => {
        corpo = await request.json();
        return new HttpResponse(null, { status: 204 });
      }),
    );

    await expect(http.post('/eco', { nome: 'Maria' })).resolves.toBeUndefined();
    expect(corpo).toEqual({ nome: 'Maria' });
  });

  it('renova o token em 401 e repete a requisição uma vez', async () => {
    const renovacoes = simularTokenVencido();
    iniciarSessao({ access_token: 'velho' });

    await expect(http.get('/recurso/1')).resolves.toEqual({ id: '1' });
    expect(renovacoes.total).toBe(1);
  });

  it.each([2, 3])(
    '%i requisições paralelas com 401 disparam uma renovação só',
    async (quantidade) => {
      const renovacoes = simularTokenVencido();
      iniciarSessao({ access_token: 'velho' });

      const respostas = await Promise.all(
        Array.from({ length: quantidade }, (_, i) => http.get(`/recurso/${i}`)),
      );

      expect(respostas).toEqual(Array.from({ length: quantidade }, (_, i) => ({ id: String(i) })));
      expect(renovacoes.total).toBe(1);
    },
  );

  it('não renova de novo quando outra chamada já trouxe o token novo', async () => {
    const renovacoes = simularTokenVencido();
    iniciarSessao({ access_token: 'velho' });

    await http.get('/recurso/1');
    await http.get('/recurso/2');

    expect(renovacoes.total).toBe(1);
  });

  it('renovação recusada avisa a perda da sessão, sem repetir e sem laço', async () => {
    let renovacoes = 0;
    let chamadas = 0;
    servidor.use(
      rede.get('/api/auth/me', () => {
        chamadas += 1;
        return HttpResponse.json({ title: 'Sessão ausente ou expirada.' }, { status: 401 });
      }),
      rede.post('/api/auth/refresh', () => {
        renovacoes += 1;
        return HttpResponse.json(
          {
            title: 'Sessão expirada. Entrar novamente para continuar.',
            status: 401,
            codigo: 'refresh_token.inativo',
          },
          { status: 401 },
        );
      }),
    );
    const perdida = vi.fn();
    const desligar = aoPerderSessao(perdida);
    iniciarSessao({ access_token: 'velho' });

    const erro = await http.get('/auth/me').catch((e: unknown) => e);

    expect(erro).toBeInstanceOf(ErroDaApi);
    expect((erro as ErroDaApi).codigo).toBe('refresh_token.inativo');
    expect(perdida).toHaveBeenCalledTimes(1);
    expect(renovacoes).toBe(1);
    expect(chamadas).toBe(1);
    desligar();
  });

  it('401 de novo depois da renovação também encerra a sessão', async () => {
    servidor.use(
      rede.get('/api/auth/me', () =>
        HttpResponse.json(
          { title: 'Sessão inválida.', codigo: 'sessao.invalida' },
          { status: 401 },
        ),
      ),
      rede.post('/api/auth/refresh', () => HttpResponse.json({ access_token: 'novo' })),
    );
    const perdida = vi.fn();
    const desligar = aoPerderSessao(perdida);
    iniciarSessao({ access_token: 'velho' });

    await expect(http.get('/auth/me')).rejects.toMatchObject({ status: 401 });
    expect(perdida).toHaveBeenCalledTimes(1);
    desligar();
  });

  it('a renovação continua se a página sair no meio, para o cookie novo não se perder', async () => {
    servidor.use(rede.post('/api/auth/refresh', () => HttpResponse.json({ access_token: 'novo' })));
    // O Request do Node descarta o keepalive, então a conferência é no que o cliente pediu ao fetch.
    const espiao = vi.spyOn(globalThis, 'fetch');

    await renovarSessao();

    expect(espiao).toHaveBeenCalledWith(
      '/api/auth/refresh',
      expect.objectContaining({ method: 'POST', keepalive: true, credentials: 'include' }),
    );
    espiao.mockRestore();
  });

  it('a renovação passa pela trava do navegador, para abas diferentes não renovarem juntas', async () => {
    servidor.use(rede.post('/api/auth/refresh', () => HttpResponse.json({ access_token: 'novo' })));
    const travas: string[] = [];
    vi.stubGlobal('navigator', {
      ...navigator,
      locks: {
        request: (nome: string, acao: () => Promise<void>) => {
          travas.push(nome);
          return acao();
        },
      },
    });

    await renovarSessao();

    expect(travas).toEqual(['gestao-de-pedidos:renovacao-de-sessao']);
    vi.unstubAllGlobals();
  });

  it('renovarSessao compartilha a mesma chamada entre quem pede junto', async () => {
    let renovacoes = 0;
    servidor.use(
      rede.post('/api/auth/refresh', async () => {
        renovacoes += 1;
        await delay(20);
        return HttpResponse.json({ access_token: 'novo' });
      }),
    );

    await Promise.all([renovarSessao(), renovarSessao()]);
    expect(renovacoes).toBe(1);
  });

  it('transforma ProblemDetails em erro tipado', async () => {
    servidor.use(
      rede.post('/api/auth/register', () =>
        HttpResponse.json(
          {
            type: 'https://tools.ietf.org/html/rfc9110#section-15.5.1',
            title: 'Dados inválidos.',
            status: 400,
            errors: { nome_da_conta: ['Campo obrigatório.'] },
            trace_id: '00-abc-01',
          },
          { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      ),
    );

    const erro = await http
      .post('/auth/register', {}, { autenticada: false })
      .catch((e: unknown) => e);

    expect(erro).toBeInstanceOf(ErroDaApi);
    expect(erro).toMatchObject({
      status: 400,
      titulo: 'Dados inválidos.',
      codigo: null,
      erros: { nome_da_conta: ['Campo obrigatório.'] },
      traceId: '00-abc-01',
    });
  });

  it('lê o código do erro de domínio e o Retry-After', async () => {
    servidor.use(
      rede.post('/api/auth/login', () =>
        HttpResponse.json(
          { title: 'Muitas requisições. Aguardar antes de tentar novamente.', status: 429 },
          { status: 429, headers: { 'Retry-After': '42' } },
        ),
      ),
    );

    await expect(http.post('/auth/login', {}, { autenticada: false })).rejects.toMatchObject({
      status: 429,
      esperarSegundos: 42,
    });
  });

  it('resposta de erro sem ProblemDetails vira o erro inesperado', async () => {
    servidor.use(rede.get('/api/auth/me', () => new HttpResponse('<html>', { status: 502 })));
    iniciarSessao({ access_token: 'abc' });

    await expect(http.get('/auth/me')).rejects.toMatchObject({
      status: 502,
      titulo: 'Erro inesperado. Tentar novamente em instantes.',
    });
  });

  it('erro de rede vira o mesmo tipo de erro, com texto próprio', async () => {
    servidor.use(rede.get('/api/auth/me', () => HttpResponse.error()));
    iniciarSessao({ access_token: 'abc' });

    const erro = await http.get('/auth/me').catch((e: unknown) => e);

    expect(erro).toBeInstanceOf(ErroDaApi);
    expect(erro).toMatchObject({ status: 0, semConexao: true, titulo: TEXTO_SEM_CONEXAO });
  });

  it('envia a chave de idempotência no header Idempotency-Key', async () => {
    let chave: string | null = null;
    servidor.use(
      rede.post('/api/orders', ({ request }) => {
        chave = request.headers.get('Idempotency-Key');
        return HttpResponse.json({ id: 'p1' }, { status: 201 });
      }),
    );
    iniciarSessao({ access_token: 'abc' });

    await http.post('/orders', {}, { chaveDeIdempotencia: '0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90' });

    expect(chave).toBe('0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90');
  });

  it('getComCabecalhos devolve o corpo e os headers da resposta', async () => {
    servidor.use(
      rede.get('/api/orders', () =>
        HttpResponse.json([{ id: 'p1' }], { headers: { 'X-Total-Count': '54' } }),
      ),
    );
    iniciarSessao({ access_token: 'abc' });

    const resposta = await http.getComCabecalhos('/orders');

    expect(resposta.corpo).toEqual([{ id: 'p1' }]);
    expect(resposta.cabecalhos.get('X-Total-Count')).toBe('54');
  });

  it('guarda o corpo do ProblemDetails no erro, com os campos próprios dele', async () => {
    const problema = { title: 'Mais de um cliente com esse nome.', status: 422, campo: 'cliente' };
    servidor.use(rede.post('/api/orders', () => HttpResponse.json(problema, { status: 422 })));
    iniciarSessao({ access_token: 'abc' });

    await expect(http.post('/orders', {})).rejects.toMatchObject({ status: 422, corpo: problema });
  });

  it('tokenDaSessao mostra o token da memória, para o leitor de SSE', () => {
    expect(tokenDaSessao()).toBeNull();
    iniciarSessao({ access_token: 'abc' });
    expect(tokenDaSessao()).toBe('abc');
  });

  it('put envia o corpo com o token e devolve o corpo da resposta', async () => {
    let recebido: { metodo: string; corpo: unknown; autorizacao: string | null } | null = null;
    servidor.use(
      rede.put('/api/customers/c1', async ({ request }) => {
        recebido = {
          metodo: request.method,
          corpo: await request.json(),
          autorizacao: request.headers.get('Authorization'),
        };
        return HttpResponse.json({ id: 'c1', nome: 'Ana' });
      }),
    );
    iniciarSessao({ access_token: 'abc' });

    await expect(http.put('/customers/c1', { nome: 'Ana' })).resolves.toEqual({
      id: 'c1',
      nome: 'Ana',
    });
    expect(recebido).toEqual({ metodo: 'PUT', corpo: { nome: 'Ana' }, autorizacao: 'Bearer abc' });
  });

  it('delete aceita o 204 sem corpo e traz o ProblemDetails no erro', async () => {
    servidor.use(
      rede.delete('/api/customers/c1', () => new HttpResponse(null, { status: 204 })),
      rede.delete('/api/customers/c2', () =>
        HttpResponse.json(
          { title: 'Cliente com pedidos não pode ser excluído.', codigo: 'cliente.com_pedidos' },
          { status: 409 },
        ),
      ),
    );
    iniciarSessao({ access_token: 'abc' });

    await expect(http.delete('/customers/c1')).resolves.toBeUndefined();
    await expect(http.delete('/customers/c2')).rejects.toMatchObject({
      status: 409,
      titulo: 'Cliente com pedidos não pode ser excluído.',
      codigo: 'cliente.com_pedidos',
    });
  });

  it('totaisDaLista lê os três headers da lista e recusa header ausente', () => {
    const cabecalhos = new Headers({ 'X-Total-Count': '45', 'X-Pagina': '2', 'X-Tamanho': '20' });

    expect(totaisDaLista(cabecalhos)).toEqual({ total: 45, pagina: 2, tamanho: 20 });
    expect(() => totaisDaLista(new Headers({ 'X-Total-Count': '45' }))).toThrow();
  });
});
