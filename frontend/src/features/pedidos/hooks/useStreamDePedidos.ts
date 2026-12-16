import { type QueryClient, useQueryClient } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';

import { useToast } from '@/shared/ui/Toast/useToast';

import { pedidosApi } from '../api/pedidosApi';
import { avisoDaMudanca } from '../model/avisos';
import type { FiltroDePedidos } from '../model/filtro';
import {
  comMudanca,
  detalheComMudanca,
  type MudancaDeStatus,
  type PaginaDePedidos,
  type PedidoDetalhado,
} from '../model/pedido';
import { CHAVES_DE_PEDIDOS } from './usePedidos';
import type { SituacaoDoTempoReal } from './tempoReal';

/**
 * Aplica o aviso no que já está na tela, sem esperar consulta: a linha e o detalhe mudam na hora.
 * O resumo e as listas que o aviso deixa erradas (filtradas por status, ou sem o pedido) consultam
 * de novo.
 */
function aplicarNoCache(queryClient: QueryClient, mudanca: MudancaDeStatus): void {
  queryClient.setQueriesData<PaginaDePedidos>({ queryKey: CHAVES_DE_PEDIDOS.listas }, (pagina) =>
    pagina
      ? { ...pagina, pedidos: pagina.pedidos.map((pedido) => comMudanca(pedido, mudanca)) }
      : pagina,
  );
  queryClient.setQueryData<PedidoDetalhado>(
    CHAVES_DE_PEDIDOS.detalhe(mudanca.pedidoId),
    (pedido) => (pedido ? detalheComMudanca(pedido, mudanca) : pedido),
  );
  void queryClient.invalidateQueries({ queryKey: CHAVES_DE_PEDIDOS.resumo });
  for (const [chave, pagina] of queryClient.getQueriesData<PaginaDePedidos>({
    queryKey: CHAVES_DE_PEDIDOS.listas,
  })) {
    const filtro = chave[2] as FiltroDePedidos | undefined;
    const temOPedido = pagina?.pedidos.some((pedido) => pedido.id === mudanca.pedidoId) ?? false;
    if (filtro?.status || !temOPedido) {
      void queryClient.invalidateQueries({ queryKey: chave, exact: true });
    }
  }
}

/**
 * Mantém o stream de mudanças de status enquanto o componente estiver montado (um por aba, aberto
 * com a sessão). Cada aviso atualiza a tela e vira um toast; clicar no toast abre o pedido.
 */
export function useStreamDePedidos(abrirPedido: (id: string) => void): SituacaoDoTempoReal {
  const queryClient = useQueryClient();
  const { mostrar } = useToast();
  const [situacao, setSituacao] = useState<SituacaoDoTempoReal>('conectando');
  // O toast guarda a função do momento do clique, que conhece a página aberta naquela hora.
  const abrir = useRef(abrirPedido);
  useEffect(() => {
    abrir.current = abrirPedido;
  });

  useEffect(() => {
    // Na primeira abertura, a tela acabou de consultar. Em qualquer abertura depois de uma queda ou
    // de um fim de stream, os avisos do intervalo se perderam e a tela consulta tudo de novo.
    let consultarAoAbrir = false;
    return pedidosApi.acompanhar({
      aoMudarSituacao: (nova) => {
        if (nova === 'caido') {
          consultarAoAbrir = true;
          setSituacao('pausado');
          return;
        }
        if (consultarAoAbrir) {
          void queryClient.invalidateQueries({ queryKey: CHAVES_DE_PEDIDOS.todas });
        }
        consultarAoAbrir = true;
        setSituacao('aberto');
      },
      aoMudarStatus: (mudanca) => {
        aplicarNoCache(queryClient, mudanca);
        mostrar({
          tom: 'neutro',
          ...avisoDaMudanca(mudanca),
          aoClicar: () => abrir.current(mudanca.pedidoId),
        });
      },
    });
  }, [queryClient, mostrar]);

  return situacao;
}
