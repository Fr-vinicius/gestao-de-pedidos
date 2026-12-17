import { http as rede, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';

import { ErroDaApi } from '@/shared/model/erroDaApi';
import { servidor, usarServidorDeTeste } from '@/shared/testes/servidor';

import { analisesApi } from './analisesApi';

usarServidorDeTeste();

describe('analisesApi', () => {
  it('envia a pergunta e converte a resposta com as consultas usadas', async () => {
    const corpos: unknown[] = [];
    servidor.use(
      rede.post('/api/analytics/ask', async ({ request }) => {
        corpos.push(await request.json());
        return HttpResponse.json({
          resposta: 'Hoje foram criados 12 pedidos.',
          consultas: [
            {
              ferramenta: 'contar_pedidos',
              argumentos: { periodo: 'hoje' },
              resultado: { quantidade: 12 },
            },
          ],
        });
      }),
    );

    const resposta = await analisesApi.perguntar('Quantos pedidos temos hoje?');

    expect(corpos).toEqual([{ pergunta: 'Quantos pedidos temos hoje?' }]);
    expect(resposta).toEqual({
      texto: 'Hoje foram criados 12 pedidos.',
      consultas: [
        {
          ferramenta: 'contar_pedidos',
          argumentos: { periodo: 'hoje' },
          resultado: { quantidade: 12 },
        },
      ],
    });
  });

  it('o 503 chega como erro da API, com o código e o texto do ProblemDetails', async () => {
    servidor.use(
      rede.post('/api/analytics/ask', () =>
        HttpResponse.json(
          {
            title: 'Módulo de perguntas desativado. Configurar a chave do provedor no .env.',
            status: 503,
            codigo: 'perguntas.desativado',
          },
          { status: 503 },
        ),
      ),
    );

    const erro: unknown = await analisesApi
      .perguntar('Quantos pedidos temos hoje?')
      .catch((e: unknown) => e);

    expect(erro).toBeInstanceOf(ErroDaApi);
    expect(erro).toMatchObject({ status: 503, codigo: 'perguntas.desativado' });
  });

  it('o status diz se o módulo está ligado', async () => {
    servidor.use(rede.get('/api/analytics/ask/status', () => HttpResponse.json({ ativo: false })));

    await expect(analisesApi.ativo()).resolves.toBe(false);
  });

  it('status fora do formato é recusado', async () => {
    servidor.use(rede.get('/api/analytics/ask/status', () => HttpResponse.json({ ativo: 'sim' })));

    await expect(analisesApi.ativo()).rejects.toThrow();
  });

  it('resposta fora do formato é recusada', async () => {
    servidor.use(rede.post('/api/analytics/ask', () => HttpResponse.json({ resposta: 12 })));

    await expect(analisesApi.perguntar('Quantos pedidos temos hoje?')).rejects.toThrow();
  });
});
