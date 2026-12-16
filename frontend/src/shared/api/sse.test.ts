import { http as rede, HttpResponse } from 'msw';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';
import { streamDeTeste } from '@/shared/testes/stream';

import { encerrarSessao, iniciarSessao } from './http';
import { abrirStream, type SituacaoDoStream } from './sse';

usarServidorDeTeste();

beforeEach(() => {
  iniciarSessao({ access_token: 'antigo' });
});

afterEach(() => {
  encerrarSessao();
  vi.useRealTimers();
});

function ouvir() {
  const situacoes: SituacaoDoStream[] = [];
  const eventos: [string, string][] = [];
  return {
    situacoes,
    eventos,
    ouvintes: {
      aoMudarSituacao: (situacao: SituacaoDoStream) => situacoes.push(situacao),
      aoEvento: (tipo: string, dados: string) => eventos.push([tipo, dados]),
    },
  };
}

function renovacaoComToken(token: string) {
  const contagem = { total: 0 };
  servidor.use(
    rede.post('/api/auth/refresh', () => {
      contagem.total += 1;
      return HttpResponse.json({ access_token: token, expira_em: '2026-12-17T14:47:05.000Z' });
    }),
  );
  return contagem;
}

describe('abrirStream', () => {
  it('abre com o token, entrega os eventos com nome e ignora o keep-alive', async () => {
    const stream = streamDeTeste();
    let autorizacao: string | null = null;
    servidor.use(
      rede.get('/api/orders/stream', ({ request }) => {
        autorizacao = request.headers.get('Authorization');
        return stream.resposta();
      }),
    );
    const { situacoes, eventos, ouvintes } = ouvir();

    const fechar = abrirStream('/orders/stream', ouvintes);
    await vi.waitFor(() => expect(situacoes).toEqual(['aberto']));
    stream.enviar(': keep-alive\n\n');
    stream.enviar('event: status\ndata: {"pedido_id":"p1"}\n\n');

    await vi.waitFor(() => expect(eventos).toEqual([['status', '{"pedido_id":"p1"}']]));
    expect(autorizacao).toBe('Bearer antigo');
    fechar();
  });

  it('401 ao abrir renova a sessão e reconecta sem avisar queda', async () => {
    const contagem = renovacaoComToken('novo');
    const autorizacoes: (string | null)[] = [];
    servidor.use(
      rede.get('/api/orders/stream', ({ request }) => {
        const autorizacao = request.headers.get('Authorization');
        autorizacoes.push(autorizacao);
        return autorizacao === 'Bearer novo'
          ? streamDeTeste().resposta()
          : HttpResponse.json({ title: 'Sessão ausente ou expirada.' }, { status: 401 });
      }),
    );
    const { situacoes, ouvintes } = ouvir();

    const fechar = abrirStream('/orders/stream', ouvintes);

    await vi.waitFor(() => expect(situacoes).toEqual(['aberto']));
    expect(autorizacoes).toEqual(['Bearer antigo', 'Bearer novo']);
    expect(contagem.total).toBe(1);
    fechar();
  });

  it('stream encerrado pelo servidor (token vencido) renova e reconecta sem avisar queda', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true, toFake: ['Date'] });
    renovacaoComToken('novo');
    const primeiro = streamDeTeste();
    const autorizacoes: (string | null)[] = [];
    servidor.use(
      rede.get('/api/orders/stream', ({ request }) => {
        autorizacoes.push(request.headers.get('Authorization'));
        return autorizacoes.length === 1 ? primeiro.resposta() : streamDeTeste().resposta();
      }),
    );
    const { situacoes, ouvintes } = ouvir();

    const fechar = abrirStream('/orders/stream', ouvintes);
    await vi.waitFor(() => expect(situacoes).toEqual(['aberto']));
    vi.setSystemTime(Date.now() + 15 * 60 * 1000);
    primeiro.fechar();

    await vi.waitFor(() => expect(situacoes).toEqual(['aberto', 'aberto']));
    expect(autorizacoes).toEqual(['Bearer antigo', 'Bearer novo']);
    fechar();
  });

  it('sem conexão avisa a queda e tenta de novo com espera crescente até abrir', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true, toFake: ['setTimeout', 'clearTimeout'] });
    let tentativas = 0;
    servidor.use(
      rede.get('/api/orders/stream', () => {
        tentativas += 1;
        return tentativas <= 2 ? HttpResponse.error() : streamDeTeste().resposta();
      }),
    );
    const { situacoes, ouvintes } = ouvir();

    const fechar = abrirStream('/orders/stream', ouvintes);
    await vi.waitFor(() => expect(situacoes).toEqual(['caido']));
    await vi.advanceTimersByTimeAsync(1000);
    await vi.waitFor(() => expect(situacoes).toEqual(['caido', 'caido']));
    // A segunda espera é de 2 segundos: na metade dela ainda não houve a terceira tentativa.
    await vi.advanceTimersByTimeAsync(1000);
    expect(tentativas).toBe(2);
    await vi.advanceTimersByTimeAsync(1000);

    await vi.waitFor(() => expect(situacoes).toEqual(['caido', 'caido', 'aberto']));
    expect(tentativas).toBe(3);
    fechar();
  });

  it('429 (limite de streams) é tratado como queda', async () => {
    servidor.use(
      rede.get('/api/orders/stream', () =>
        HttpResponse.json({ title: 'Muitas requisições.' }, { status: 429 }),
      ),
    );
    const { situacoes, ouvintes } = ouvir();

    const fechar = abrirStream('/orders/stream', ouvintes);

    await vi.waitFor(() => expect(situacoes).toEqual(['caido']));
    fechar();
  });

  it('renovação recusada encerra as tentativas sem avisar queda', async () => {
    let renovacoes = 0;
    servidor.use(
      rede.get('/api/orders/stream', () =>
        HttpResponse.json({ title: 'Sessão ausente ou expirada.' }, { status: 401 }),
      ),
      rede.post('/api/auth/refresh', () => {
        renovacoes += 1;
        return HttpResponse.json({ title: 'Sessão expirada.' }, { status: 401 });
      }),
    );
    const { situacoes, ouvintes } = ouvir();

    abrirStream('/orders/stream', ouvintes);

    await vi.waitFor(() => expect(renovacoes).toBe(1));
    await new Promise((resolver) => setTimeout(resolver, 50));
    expect(situacoes).toEqual([]);
  });

  it('fechar encerra o stream e não tenta de novo', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true, toFake: ['setTimeout', 'clearTimeout'] });
    let tentativas = 0;
    servidor.use(
      rede.get('/api/orders/stream', () => {
        tentativas += 1;
        return HttpResponse.error();
      }),
    );
    const { situacoes, ouvintes } = ouvir();

    const fechar = abrirStream('/orders/stream', ouvintes);
    await vi.waitFor(() => expect(situacoes).toEqual(['caido']));
    fechar();
    await vi.advanceTimersByTimeAsync(20000);

    expect(tentativas).toBe(1);
  });
});
