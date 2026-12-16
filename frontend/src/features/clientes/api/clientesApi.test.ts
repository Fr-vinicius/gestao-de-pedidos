import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { clientesApi } from './clientesApi';

usarServidorDeTeste();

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
});
