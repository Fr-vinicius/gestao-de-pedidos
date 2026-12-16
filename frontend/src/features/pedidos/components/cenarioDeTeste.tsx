import { http as rede, HttpResponse } from 'msw';
import { Outlet } from 'react-router';

import { renderizarRotas } from '@/shared/testes/renderizar';
import { servidor } from '@/shared/testes/servidor';
import { streamDeTeste } from '@/shared/testes/stream';

import { PaginaDeNovoPedido } from './PaginaDeNovoPedido';
import { PaginaDePedidos } from './PaginaDePedidos';
import { PainelDoPedido } from './PainelDoPedido';
import { TempoRealDePedidos } from './TempoRealDePedidos';

// Apoio dos testes das telas de pedidos: os pedidos no formato da API, a API simulada e as rotas.

export interface PedidoDaApi {
  id: string;
  cliente: string;
  produto: string;
  cliente_id: string;
  produto_id: string;
  valor: number;
  status: 'Pendente' | 'Processando' | 'Finalizado';
  data_criacao: string;
}

export function pedidoDaApi(parcial: Partial<PedidoDaApi> & { id: string }): PedidoDaApi {
  return {
    cliente: 'Maria Souza',
    produto: 'Curso de Excel',
    cliente_id: '0193f6a3-0000-7000-8000-000000000001',
    produto_id: '0193f6a4-0000-7000-8000-000000000001',
    valor: 249.9,
    status: 'Finalizado',
    data_criacao: '2026-12-10T13:00:00.000Z',
    ...parcial,
  };
}

export const PEDIDOS = [
  pedidoDaApi({ id: '0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90', status: 'Pendente' }),
  pedidoDaApi({
    id: '0193f6a2-7c1e-7b3a-9c51-2f4e8d1c0ffe',
    cliente: 'João Lima',
    produto: 'Mouse sem fio',
    valor: 1234.56,
  }),
  pedidoDaApi({ id: '0193f6a2-7c1e-7b3a-9c51-2f4e8d1abcde', cliente: 'Ana Reis' }),
];

export function historicoAte(status: PedidoDaApi['status']) {
  const passos = [
    { status_anterior: null, status_novo: 'Pendente', ocorrido_em: '2026-12-10T13:00:00.000Z' },
    {
      status_anterior: 'Pendente',
      status_novo: 'Processando',
      ocorrido_em: '2026-12-10T13:00:01.000Z',
    },
    {
      status_anterior: 'Processando',
      status_novo: 'Finalizado',
      ocorrido_em: '2026-12-10T13:00:06.000Z',
    },
  ];
  return passos.slice(0, ['Pendente', 'Processando', 'Finalizado'].indexOf(status) + 1);
}

export function cabecalhosDaPagina(total: number, pagina = 1, tamanho = 20) {
  return {
    'X-Total-Count': String(total),
    'X-Pagina': String(pagina),
    'X-Tamanho': String(tamanho),
  };
}

interface ApiSimulada {
  pedidos?: PedidoDaApi[];
  total?: number;
  resumo?: { pendente: number; processando: number; finalizado: number };
}

/**
 * A API dos pedidos: lista, resumo, detalhe (com o histórico até o status do pedido), a renovação da
 * sessão e o stream, aberto e controlado pelo teste. Devolve as URLs pedidas e o stream.
 */
export function servirApi({
  pedidos = PEDIDOS,
  total = pedidos.length,
  resumo = { pendente: 1, processando: 0, finalizado: 2 },
}: ApiSimulada = {}) {
  const pedidas: URL[] = [];
  const stream = streamDeTeste();
  servidor.use(
    rede.post('/api/auth/refresh', () =>
      HttpResponse.json({ access_token: 'token-do-teste', expira_em: '2026-12-17T14:47:05.000Z' }),
    ),
    rede.get('/api/orders', ({ request }) => {
      pedidas.push(new URL(request.url));
      return HttpResponse.json(pedidos, { headers: cabecalhosDaPagina(total) });
    }),
    rede.get('/api/orders/summary', () => HttpResponse.json(resumo)),
    rede.get('/api/orders/stream', () => stream.resposta()),
    rede.get('/api/orders/:id', ({ params }) => {
      const pedido = pedidos.find((item) => item.id === params.id);
      return pedido
        ? HttpResponse.json({ ...pedido, historico: historicoAte(pedido.status) })
        : HttpResponse.json(
            { title: 'Pedido não encontrado.', status: 404, codigo: 'pedido.nao_encontrado' },
            { status: 404 },
          );
    }),
  );
  return { pedidas, stream };
}

/** As rotas de pedidos como no app, com o tempo real em volta. */
export function renderizarPedidos(caminho: string) {
  return renderizarRotas(
    [
      {
        element: (
          <TempoRealDePedidos lista="/pedidos">
            <Outlet />
          </TempoRealDePedidos>
        ),
        children: [
          {
            path: '/pedidos',
            children: [
              {
                element: <PaginaDePedidos />,
                children: [{ index: true }, { path: ':id', element: <PainelDoPedido /> }],
              },
              { path: 'novo', element: <PaginaDeNovoPedido /> },
            ],
          },
          { path: '/clientes', element: <h1>Clientes</h1> },
        ],
      },
    ],
    caminho,
  );
}

/** O texto de um evento `status` do stream, no formato do contrato. */
export function eventoDeStatus(
  pedido: PedidoDaApi,
  statusAnterior: PedidoDaApi['status'],
  statusNovo: PedidoDaApi['status'],
) {
  const dados = {
    event_type: 'OrderStatusChanged',
    correlation_id: pedido.id,
    versao: 1,
    pedido_id: pedido.id,
    conta_id: '0193f6a0-1d2e-7f40-8a11-5b6c7d8e9f01',
    status_anterior: statusAnterior,
    status_novo: statusNovo,
    ocorrido_em: '2026-12-10T13:00:01.000Z',
    cliente_nome: pedido.cliente,
    produto_nome: pedido.produto,
  };
  return `event: status\ndata: ${JSON.stringify(dados)}\n\n`;
}
