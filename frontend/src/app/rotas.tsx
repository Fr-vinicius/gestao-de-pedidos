import { Navigate, type RouteObject } from 'react-router';

import { PaginaDePerguntas } from '@/features/analises';
import { PaginaDeCadastro, PaginaDeEntrada, RotaProtegida, RotaPublica } from '@/features/auth';
import { PaginaDeClientes } from '@/features/clientes';
import { PaginaDeNovoPedido, PaginaDePedidos, PainelDoPedido } from '@/features/pedidos';
import { PaginaDeProdutos } from '@/features/produtos';

import { LayoutDoApp } from './LayoutDoApp';
import { MolduraEmCarregamento } from './MolduraEmCarregamento';
import { CAMINHOS, type HandleDaRota } from './navegacao';
import { PaginaNaoEncontrada } from './PaginaNaoEncontrada';

export const rotas: RouteObject[] = [
  {
    element: <RotaPublica inicio={CAMINHOS.pedidos} />,
    children: [
      { path: CAMINHOS.entrada, element: <PaginaDeEntrada cadastro={CAMINHOS.cadastro} /> },
      { path: CAMINHOS.cadastro, element: <PaginaDeCadastro entrada={CAMINHOS.entrada} /> },
    ],
  },
  {
    element: (
      <RotaProtegida entrada={CAMINHOS.entrada} emCarregamento={<MolduraEmCarregamento />} />
    ),
    children: [
      {
        element: <LayoutDoApp />,
        children: [
          { path: '/', element: <Navigate to={CAMINHOS.pedidos} replace /> },
          {
            path: CAMINHOS.pedidos,
            handle: { titulo: 'Pedidos' } satisfies HandleDaRota,
            children: [
              {
                // A lista fica montada com o painel do pedido por cima, sem perder os filtros.
                element: <PaginaDePedidos />,
                children: [{ index: true }, { path: ':id', element: <PainelDoPedido /> }],
              },
              {
                path: 'novo',
                element: <PaginaDeNovoPedido />,
                handle: { titulo: 'Novo pedido' } satisfies HandleDaRota,
              },
            ],
          },
          {
            path: CAMINHOS.clientes,
            element: <PaginaDeClientes />,
            handle: { titulo: 'Clientes' } satisfies HandleDaRota,
          },
          {
            path: CAMINHOS.produtos,
            element: <PaginaDeProdutos />,
            handle: { titulo: 'Produtos' } satisfies HandleDaRota,
          },
          {
            path: CAMINHOS.perguntas,
            element: <PaginaDePerguntas />,
            handle: { titulo: 'Perguntas' } satisfies HandleDaRota,
          },
        ],
      },
    ],
  },
  { path: '*', element: <PaginaNaoEncontrada /> },
];
