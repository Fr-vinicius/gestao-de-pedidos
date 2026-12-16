import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';

import { gerarChaveDeIdempotencia } from '@/shared/lib/idempotencia';

import { falhaAoCriar, pedidosApi } from '../api/pedidosApi';
import type { FalhaAoCriarPedido, NovoPedido } from '../model/novoPedido';
import type { Pedido } from '../model/pedido';
import { CHAVES_DE_PEDIDOS } from './usePedidos';

interface RetornosDoEnvio {
  aoCriar: (pedido: Pedido) => void;
  aoFalhar: (falha: FalhaAoCriarPedido) => void;
}

/**
 * Criação do pedido. A Idempotency-Key nasce quando a página abre e vale para todo reenvio dela:
 * duplo clique ou nova tentativa depois de erro de rede não criam pedido duplicado.
 */
export function useCriarPedido() {
  const queryClient = useQueryClient();
  const [chave] = useState(gerarChaveDeIdempotencia);
  const mutacao = useMutation({
    mutationFn: (dados: NovoPedido) => pedidosApi.criar(dados, chave),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: CHAVES_DE_PEDIDOS.todas }),
  });

  return {
    enviando: mutacao.isPending,
    enviar(dados: NovoPedido, { aoCriar, aoFalhar }: RetornosDoEnvio) {
      if (mutacao.isPending) {
        return;
      }
      mutacao.mutate(dados, {
        onSuccess: aoCriar,
        onError: (erro) => aoFalhar(falhaAoCriar(erro)),
      });
    },
  };
}
