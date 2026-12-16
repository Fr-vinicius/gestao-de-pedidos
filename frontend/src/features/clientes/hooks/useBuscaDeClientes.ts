import { keepPreviousData, useQuery } from '@tanstack/react-query';

import { clientesApi } from '../api/clientesApi';

const TAMANHO_DA_LISTA = 20;
// Homônimos aparecem todos: a consulta pelo nome exato traz até o teto da API.
const TAMANHO_DOS_HOMONIMOS = 100;
const VALIDADE_MS = 30_000;

/**
 * Os clientes para o seletor: os de nome igual ao termo primeiro (todos, para a pessoa escolher entre
 * homônimos), depois os que contêm o termo.
 */
export function useBuscaDeClientes(termo: string, ativo: boolean) {
  const parecidos = useQuery({
    queryKey: ['clientes', 'busca', termo],
    queryFn: () => clientesApi.listar({ busca: termo, tamanho: TAMANHO_DA_LISTA }),
    enabled: ativo,
    placeholderData: keepPreviousData,
    staleTime: VALIDADE_MS,
  });
  const exatos = useQuery({
    queryKey: ['clientes', 'nome', termo],
    queryFn: () => clientesApi.listar({ nome: termo, tamanho: TAMANHO_DOS_HOMONIMOS }),
    enabled: ativo && termo !== '',
    staleTime: VALIDADE_MS,
  });

  const homonimos = exatos.data ?? [];
  const idsDosHomonimos = new Set(homonimos.map((cliente) => cliente.id));
  return {
    clientes: [
      ...homonimos,
      ...(parecidos.data ?? []).filter((cliente) => !idsDosHomonimos.has(cliente.id)),
    ],
    buscando: parecidos.isFetching || exatos.isFetching,
    erro: parecidos.error ?? exatos.error,
  };
}
