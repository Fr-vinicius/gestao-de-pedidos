import { keepPreviousData, useQuery } from '@tanstack/react-query';

import { pedidosApi } from '../api/pedidosApi';
import type { FiltroDePedidos } from '../model/filtro';
import { useIntervaloDeConsulta } from './tempoReal';

export const CHAVES_DE_PEDIDOS = {
  todas: ['pedidos'] as const,
  listas: ['pedidos', 'lista'] as const,
  lista: (filtro: FiltroDePedidos) => ['pedidos', 'lista', filtro] as const,
  resumo: ['pedidos', 'resumo'] as const,
  detalhe: (id: string) => ['pedidos', 'detalhe', id] as const,
};

/** A página da lista. Trocar filtro ou página mantém a anterior na tela até a nova chegar. */
export function useListaDePedidos(filtro: FiltroDePedidos) {
  return useQuery({
    queryKey: CHAVES_DE_PEDIDOS.lista(filtro),
    queryFn: () => pedidosApi.listar(filtro),
    placeholderData: keepPreviousData,
    refetchInterval: useIntervaloDeConsulta(),
  });
}

export function useResumoDePedidos() {
  return useQuery({
    queryKey: CHAVES_DE_PEDIDOS.resumo,
    queryFn: pedidosApi.resumir,
    refetchInterval: useIntervaloDeConsulta(),
  });
}

export function usePedido(id: string) {
  return useQuery({
    queryKey: CHAVES_DE_PEDIDOS.detalhe(id),
    queryFn: () => pedidosApi.obter(id),
    refetchInterval: useIntervaloDeConsulta(),
  });
}
