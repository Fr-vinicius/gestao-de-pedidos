import type { ReactNode } from 'react';
import { useLocation, useNavigate } from 'react-router';

import { ContextoDoTempoReal } from '../hooks/tempoReal';
import { useStreamDePedidos } from '../hooks/useStreamDePedidos';

interface TempoRealDePedidosProps {
  /** Caminho da lista de pedidos: o toast de status abre o pedido em `<lista>/<id>`. */
  lista: string;
  children: ReactNode;
}

/**
 * Mantém o tempo real dos pedidos enquanto a sessão está aberta, e diz às telas se ele está de pé.
 * Fica na moldura do app: um stream só por aba, fechado ao sair.
 */
export function TempoRealDePedidos({ lista, children }: TempoRealDePedidosProps) {
  const navegar = useNavigate();
  const local = useLocation();
  // Da lista, o toast abre o pedido sem perder os filtros; de outra tela, abre a lista sem filtro.
  const naLista = local.pathname === lista || local.pathname.startsWith(`${lista}/`);
  const situacao = useStreamDePedidos((id) =>
    navegar({ pathname: `${lista}/${id}`, search: naLista ? local.search : '' }),
  );

  return <ContextoDoTempoReal value={situacao}>{children}</ContextoDoTempoReal>;
}
