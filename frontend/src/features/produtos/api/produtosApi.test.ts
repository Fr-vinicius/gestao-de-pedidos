import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { ErroDaApi } from '@/shared/model/erroDaApi';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { corpoDoProduto, falhaAoSalvarProduto, produtosApi } from './produtosApi';

usarServidorDeTeste();

const DTO = {
  id: 'x1',
  nome: 'Curso de Excel',
  preco: 249.9,
  criado_em: '2026-12-10T13:00:00.000Z',
};
const MODELO = {
  id: 'x1',
  nome: 'Curso de Excel',
  preco: 249.9,
  criadoEm: new Date('2026-12-10T13:00:00.000Z'),
};

describe('produtosApi', () => {
  it('lista com busca e tamanho, e converte para o modelo com o preço', async () => {
    const urls: URL[] = [];
    servidor.use(
      rede.get('/api/products', ({ request }) => {
        urls.push(new URL(request.url));
        return HttpResponse.json([
          { id: 'p1', nome: 'Curso de Excel', preco: 249.9, criado_em: '2026-12-10T13:00:00.000Z' },
        ]);
      }),
    );

    const produtos = await produtosApi.listar({ busca: 'curso', tamanho: 20 });

    expect(urls[0]?.searchParams.toString()).toBe('tamanho=20&busca=curso');
    expect(produtos).toEqual([
      {
        id: 'p1',
        nome: 'Curso de Excel',
        preco: 249.9,
        criadoEm: new Date('2026-12-10T13:00:00.000Z'),
      },
    ]);
  });

  it('resposta fora do formato é recusada', async () => {
    servidor.use(rede.get('/api/products', () => HttpResponse.json([{ id: 'p1', preco: '10' }])));

    await expect(produtosApi.listar({ tamanho: 20 })).rejects.toThrow();
  });

  it('a página da lista vai com busca, ordem com o nome da API, página e tamanho, e os totais vêm dos headers', async () => {
    const urls: URL[] = [];
    servidor.use(
      rede.get('/api/products', ({ request }) => {
        urls.push(new URL(request.url));
        return HttpResponse.json([DTO], {
          headers: { 'X-Total-Count': '41', 'X-Pagina': '3', 'X-Tamanho': '20' },
        });
      }),
    );

    const pagina = await produtosApi.listarPagina({
      busca: 'mar',
      ordem: { campo: 'preco', direcao: 'desc' },
      pagina: 3,
      tamanho: 20,
    });

    expect(urls[0]?.searchParams.toString()).toBe(
      'tamanho=20&pagina=3&busca=mar&ordem=preco%3Adesc',
    );
    expect(pagina).toEqual({ itens: [MODELO], total: 41, pagina: 3, tamanho: 20 });
  });

  it('cria com a Idempotency-Key e o corpo da API, e lê o produto criado', async () => {
    const envios: { corpo: unknown; chave: string | null }[] = [];
    servidor.use(
      rede.post('/api/products', async ({ request }) => {
        envios.push({ corpo: await request.json(), chave: request.headers.get('Idempotency-Key') });
        return HttpResponse.json(DTO, { status: 201, headers: { Location: '/products/x1' } });
      }),
    );

    const criado = await produtosApi.criar({ nome: 'Curso de Excel', preco: 249.9 }, 'chave-1');

    expect(envios).toEqual([{ corpo: { nome: 'Curso de Excel', preco: 249.9 }, chave: 'chave-1' }]);
    expect(criado).toEqual(MODELO);
  });

  it('altera pelo PUT no id, com o cadastro inteiro', async () => {
    let recebido: { id: unknown; corpo: unknown } | null = null;
    servidor.use(
      rede.put('/api/products/:id', async ({ request, params }) => {
        recebido = { id: params.id, corpo: await request.json() };
        return HttpResponse.json(DTO);
      }),
    );

    await expect(
      produtosApi.alterar('x1', { nome: 'Curso de Excel', preco: 249.9 }),
    ).resolves.toEqual(MODELO);
    expect(recebido).toEqual({ id: 'x1', corpo: { nome: 'Curso de Excel', preco: 249.9 } });
  });

  it('exclui pelo DELETE no id; o 409 chega como erro da API', async () => {
    servidor.use(
      rede.delete('/api/products/x1', () => new HttpResponse(null, { status: 204 })),
      rede.delete('/api/products/x2', () =>
        HttpResponse.json(
          { title: 'Produto com pedidos não pode ser excluído.', codigo: 'produto.com_pedidos' },
          { status: 409 },
        ),
      ),
    );

    await expect(produtosApi.excluir('x1')).resolves.toBeUndefined();
    await expect(produtosApi.excluir('x2')).rejects.toMatchObject({
      status: 409,
      titulo: 'Produto com pedidos não pode ser excluído.',
    });
  });

  it('o corpo e a falha do formulário', () => {
    expect(corpoDoProduto({ nome: 'Curso de Excel', preco: 249.9 })).toEqual({
      nome: 'Curso de Excel',
      preco: 249.9,
    });
    const erro = new ErroDaApi({
      status: 400,
      titulo: 'Dados inválidos.',
      erros: { preco: ['Valor deve ser maior que zero.'] },
    });
    expect(falhaAoSalvarProduto(erro)).toEqual({
      erros: { preco: 'Valor deve ser maior que zero.' },
      geral: null,
    });
    expect(
      falhaAoSalvarProduto(new ErroDaApi({ status: 404, titulo: 'Produto não encontrado.' })),
    ).toEqual({ erros: {}, geral: 'Produto não encontrado.' });
  });
});
