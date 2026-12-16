import { keepPreviousData, useQuery } from '@tanstack/react-query';

import { produtosApi } from '../api/produtosApi';

const TAMANHO_DA_LISTA = 20;
// Homônimos aparecem todos: a consulta pelo nome exato traz até o teto da API.
const TAMANHO_DOS_HOMONIMOS = 100;
const VALIDADE_MS = 30_000;

/**
 * Os produtos para o seletor: os de nome igual ao termo primeiro (todos, para a pessoa escolher entre
 * homônimos), depois os que contêm o termo.
 */
export function useBuscaDeProdutos(termo: string, ativo: boolean) {
  const parecidos = useQuery({
    queryKey: ['produtos', 'busca', termo],
    queryFn: () => produtosApi.listar({ busca: termo, tamanho: TAMANHO_DA_LISTA }),
    enabled: ativo,
    placeholderData: keepPreviousData,
    staleTime: VALIDADE_MS,
  });
  const exatos = useQuery({
    queryKey: ['produtos', 'nome', termo],
    queryFn: () => produtosApi.listar({ nome: termo, tamanho: TAMANHO_DOS_HOMONIMOS }),
    enabled: ativo && termo !== '',
    staleTime: VALIDADE_MS,
  });

  const homonimos = exatos.data ?? [];
  const idsDosHomonimos = new Set(homonimos.map((produto) => produto.id));
  return {
    produtos: [
      ...homonimos,
      ...(parecidos.data ?? []).filter((produto) => !idsDosHomonimos.has(produto.id)),
    ],
    buscando: parecidos.isFetching || exatos.isFetching,
    erro: parecidos.error ?? exatos.error,
  };
}
