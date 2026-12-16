import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';

import { gerarChaveDeIdempotencia } from '@/shared/lib/idempotencia';
import { ehNaoEncontrado, type FalhaDoFormulario } from '@/shared/model/erroDaApi';
import type { FiltroDaLista } from '@/shared/model/filtroDaLista';

import { clientesApi, falhaAoSalvarCliente } from '../api/clientesApi';
import type { CampoDoCliente, Cliente, DadosDoCliente } from '../model/cliente';

// Todas as consultas de clientes (a lista da tela e as buscas do seletor do pedido) começam com
// 'clientes': um cadastro alterado invalida as duas de uma vez.
export const CHAVES_DE_CLIENTES = {
  todas: ['clientes'] as const,
  lista: (filtro: FiltroDaLista) => ['clientes', 'lista', filtro] as const,
};

/** A página da lista. Trocar busca ou página mantém a anterior na tela até a nova chegar. */
export function useListaDeClientes(filtro: FiltroDaLista) {
  return useQuery({
    queryKey: CHAVES_DE_CLIENTES.lista(filtro),
    queryFn: () => clientesApi.listarPagina(filtro),
    placeholderData: keepPreviousData,
  });
}

interface RetornosDoSalvar {
  aoSalvar: (cliente: Cliente) => void;
  aoFalhar: (falha: FalhaDoFormulario<CampoDoCliente>) => void;
}

/**
 * Cadastro (sem cliente) ou alteração (com o cliente aberto). A Idempotency-Key do cadastro nasce
 * quando o modal abre e vale para todo reenvio dele.
 */
export function useSalvarCliente(cliente: Cliente | null) {
  const queryClient = useQueryClient();
  const [chave] = useState(gerarChaveDeIdempotencia);
  const mutacao = useMutation({
    mutationFn: (dados: DadosDoCliente) =>
      cliente ? clientesApi.alterar(cliente.id, dados) : clientesApi.criar(dados, chave),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVES_DE_CLIENTES.todas }),
    onError: (erro) => {
      if (ehNaoEncontrado(erro)) {
        void queryClient.invalidateQueries({ queryKey: CHAVES_DE_CLIENTES.todas });
      }
    },
  });

  return {
    enviando: mutacao.isPending,
    enviar(dados: DadosDoCliente, { aoSalvar, aoFalhar }: RetornosDoSalvar) {
      if (mutacao.isPending) {
        return;
      }
      mutacao.mutate(dados, {
        onSuccess: aoSalvar,
        onError: (erro) => aoFalhar(falhaAoSalvarCliente(erro)),
      });
    },
  };
}

interface RetornosDoExcluir {
  aoExcluir: () => void;
  /** O erro como veio: quem mostra decide entre o diálogo (409) e o aviso de que sumiu (404). */
  aoFalhar: (erro: unknown) => void;
}

export function useExcluirCliente() {
  const queryClient = useQueryClient();
  const mutacao = useMutation({
    mutationFn: (id: string) => clientesApi.excluir(id),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVES_DE_CLIENTES.todas }),
    onError: (erro) => {
      if (ehNaoEncontrado(erro)) {
        void queryClient.invalidateQueries({ queryKey: CHAVES_DE_CLIENTES.todas });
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
