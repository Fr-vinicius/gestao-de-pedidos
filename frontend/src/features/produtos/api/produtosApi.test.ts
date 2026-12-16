import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { produtosApi } from './produtosApi';

usarServidorDeTeste();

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
});
