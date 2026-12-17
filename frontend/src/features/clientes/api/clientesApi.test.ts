import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { ErroDaApi } from '@/shared/model/erroDaApi';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { corpoDoCliente, falhaAoSalvarCliente, clientesApi } from './clientesApi';

usarServidorDeTeste();

const DTO = {
  id: 'x1',
  nome: 'Maria Souza',
  email: null,
  criado_em: '2026-12-10T13:00:00.000Z',
};
const MODELO = {
  id: 'x1',
  nome: 'Maria Souza',
  email: null,
  criadoEm: new Date('2026-12-10T13:00:00.000Z'),
};

describe('clientesApi', () => {
  it('lista com busca, nome exato e tamanho, e converte para o modelo', async () => {
    const urls: URL[] = [];
    servidor.use(
      rede.get('/api/customers', ({ request }) => {
        urls.push(new URL(request.url));
        return HttpResponse.json([
          { id: 'c1', nome: 'Maria Souza', email: null, criado_em: '2026-12-10T13:00:00.000Z' },
        ]);
      }),
    );

    const clientes = await clientesApi.listar({ busca: 'mar', nome: 'Maria Souza', tamanho: 20 });

    expect(urls[0]?.searchParams.toString()).toBe('tamanho=20&busca=mar&nome=Maria+Souza');
    expect(clientes).toEqual([
      {
        id: 'c1',
        nome: 'Maria Souza',
        email: null,
        criadoEm: new Date('2026-12-10T13:00:00.000Z'),
      },
    ]);
  });

  it('resposta fora do formato é recusada', async () => {
    servidor.use(rede.get('/api/customers', () => HttpResponse.json([{ id: 'c1' }])));

    await expect(clientesApi.listar({ tamanho: 20 })).rejects.toThrow();
  });

  it('a página da lista vai com busca, ordem com o nome da API, página e tamanho, e os totais vêm dos headers', async () => {
    const urls: URL[] = [];
    servidor.use(
      rede.get('/api/customers', ({ request }) => {
        urls.push(new URL(request.url));
        return HttpResponse.json([DTO], {
          headers: { 'X-Total-Count': '41', 'X-Pagina': '3', 'X-Tamanho': '20' },
        });
      }),
    );

    const pagina = await clientesApi.listarPagina({
      busca: 'mar',
      ordem: { campo: 'data', direcao: 'desc' },
      pagina: 3,
      tamanho: 20,
    });

    expect(urls[0]?.searchParams.toString()).toBe(
      'tamanho=20&pagina=3&busca=mar&ordem=criado_em%3Adesc',
    );
    expect(pagina).toEqual({ itens: [MODELO], total: 41, pagina: 3, tamanho: 20 });
  });

  it('cria com a Idempotency-Key e o corpo da API, e lê o cliente criado', async () => {
    const envios: { corpo: unknown; chave: string | null }[] = [];
    servidor.use(
      rede.post('/api/customers', async ({ request }) => {
        envios.push({ corpo: await request.json(), chave: request.headers.get('Idempotency-Key') });
        return HttpResponse.json(DTO, { status: 201, headers: { Location: '/customers/x1' } });
      }),
    );

    const criado = await clientesApi.criar({ nome: 'Maria Souza', email: null }, 'chave-1');

    expect(envios).toEqual([{ corpo: { nome: 'Maria Souza', email: null }, chave: 'chave-1' }]);
    expect(criado).toEqual(MODELO);
  });

  it('altera pelo PUT no id, com o cadastro inteiro', async () => {
    let recebido: { id: unknown; corpo: unknown } | null = null;
    servidor.use(
      rede.put('/api/customers/:id', async ({ request, params }) => {
        recebido = { id: params.id, corpo: await request.json() };
        return HttpResponse.json(DTO);
      }),
    );

    await expect(clientesApi.alterar('x1', { nome: 'Maria Souza', email: null })).resolves.toEqual(
      MODELO,
    );
    expect(recebido).toEqual({ id: 'x1', corpo: { nome: 'Maria Souza', email: null } });
  });

  it('exclui pelo DELETE no id; o 409 chega como erro da API', async () => {
    servidor.use(
      rede.delete('/api/customers/x1', () => new HttpResponse(null, { status: 204 })),
      rede.delete('/api/customers/x2', () =>
        HttpResponse.json(
          { title: 'Cliente com pedidos não pode ser excluído.', codigo: 'cliente.com_pedidos' },
          { status: 409 },
        ),
      ),
    );

    await expect(clientesApi.excluir('x1')).resolves.toBeUndefined();
    await expect(clientesApi.excluir('x2')).rejects.toMatchObject({
      status: 409,
      titulo: 'Cliente com pedidos não pode ser excluído.',
    });
  });

  it('o corpo e a falha do formulário', () => {
    expect(corpoDoCliente({ nome: 'Maria Souza', email: null })).toEqual({
      nome: 'Maria Souza',
      email: null,
    });
    const erro = new ErroDaApi({
      status: 400,
      titulo: 'Dados inválidos.',
      erros: { email: ['E-mail inválido. Use o formato nome@dominio.com.'] },
    });
    expect(falhaAoSalvarCliente(erro)).toEqual({
      erros: { email: 'E-mail inválido. Use o formato nome@dominio.com.' },
      geral: null,
    });
    expect(
      falhaAoSalvarCliente(new ErroDaApi({ status: 404, titulo: 'Cliente não encontrado.' })),
    ).toEqual({ erros: {}, geral: 'Cliente não encontrado.' });
  });
});
