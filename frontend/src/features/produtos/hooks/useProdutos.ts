import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';

import { gerarChaveDeIdempotencia } from '@/shared/lib/idempotencia';
import { ehNaoEncontrado, type FalhaDoFormulario } from '@/shared/model/erroDaApi';
import type { FiltroDaLista } from '@/shared/model/filtroDaLista';

import { falhaAoSalvarProduto, produtosApi } from '../api/produtosApi';
import type { CampoDoProduto, DadosDoProduto, Produto } from '../model/produto';

// Todas as consultas de produtos (a lista da tela e as buscas do seletor do pedido) começam com
// 'produtos': um cadastro alterado invalida as duas de uma vez.
export const CHAVES_DE_PRODUTOS = {
  todas: ['produtos'] as const,
  lista: (filtro: FiltroDaLista) => ['produtos', 'lista', filtro] as const,
};

/** A página da lista. Trocar busca ou página mantém a anterior na tela até a nova chegar. */
export function useListaDeProdutos(filtro: FiltroDaLista) {
  return useQuery({
    queryKey: CHAVES_DE_PRODUTOS.lista(filtro),
    queryFn: () => produtosApi.listarPagina(filtro),
    placeholderData: keepPreviousData,
  });
}

interface RetornosDoSalvar {
  aoSalvar: (produto: Produto) => void;
  aoFalhar: (falha: FalhaDoFormulario<CampoDoProduto>) => void;
}

/**
 * Cadastro (sem produto) ou alteração (com o produto aberto). A Idempotency-Key do cadastro nasce
 * quando o modal abre e vale para todo reenvio dele.
 */
export function useSalvarProduto(produto: Produto | null) {
  const queryClient = useQueryClient();
  const [chave] = useState(gerarChaveDeIdempotencia);
  const mutacao = useMutation({
    mutationFn: (dados: DadosDoProduto) =>
      produto ? produtosApi.alterar(produto.id, dados) : produtosApi.criar(dados, chave),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVES_DE_PRODUTOS.todas }),
    onError: (erro) => {
      if (ehNaoEncontrado(erro)) {
        void queryClient.invalidateQueries({ queryKey: CHAVES_DE_PRODUTOS.todas });
      }
    },
  });

  return {
    enviando: mutacao.isPending,
    enviar(dados: DadosDoProduto, { aoSalvar, aoFalhar }: RetornosDoSalvar) {
      if (mutacao.isPending) {
        return;
      }
      mutacao.mutate(dados, {
        onSuccess: aoSalvar,
        onError: (erro) => aoFalhar(falhaAoSalvarProduto(erro)),
      });
    },
  };
}

interface RetornosDoExcluir {
  aoExcluir: () => void;
  /** O erro como veio: quem mostra decide entre o diálogo (409) e o aviso de que sumiu (404). */
  aoFalhar: (erro: unknown) => void;
}

export function useExcluirProduto() {
  const queryClient = useQueryClient();
  const mutacao = useMutation({
    mutationFn: (id: string) => produtosApi.excluir(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVES_DE_PRODUTOS.todas }),
    onError: (erro) => {
      if (ehNaoEncontrado(erro)) {
        void queryClient.invalidateQueries({ queryKey: CHAVES_DE_PRODUTOS.todas });
      }
    },
  });

  return {
    excluindo: mutacao.isPending,
    excluir(id: string, { aoExcluir, aoFalhar }: RetornosDoExcluir) {
      if (mutacao.isPending) {
        return;
      }
      mutacao.mutate(id, { onSuccess: aoExcluir, onError: aoFalhar });
    },
  };
}
