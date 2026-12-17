import {
  FILTRO_DA_LISTA_PADRAO,
  filtroDaListaDaUrl,
  type FiltroOrdenado,
} from '@/shared/model/filtroDaLista';
import {
  ehOrdemPadrao,
  type OrdemDaLista,
  type OrdenacaoDaLista,
  ordemDaUrl,
  proximaOrdemDaLista,
  textoDaOrdem,
} from '@/shared/model/ordemDaLista';

import { STATUS_DO_PEDIDO, type StatusDoPedido } from './pedido';

// Os filtros da lista moram na URL: voltar, recarregar e compartilhar o endereço mantêm a lista.

export const CAMPOS_DE_ORDEM = ['data', 'valor', 'cliente', 'produto'] as const;
export type CampoDeOrdem = (typeof CAMPOS_DE_ORDEM)[number];
export type OrdemDosPedidos = OrdemDaLista<CampoDeOrdem>;

export const ORDENACAO_DOS_PEDIDOS: OrdenacaoDaLista<CampoDeOrdem> = {
  campos: CAMPOS_DE_ORDEM,
  padrao: { campo: 'data', direcao: 'desc' },
  direcaoInicial: { cliente: 'asc', produto: 'asc', valor: 'desc', data: 'desc' },
};

export interface FiltroDePedidos extends FiltroOrdenado<CampoDeOrdem> {
  status: StatusDoPedido | null;
}

export const FILTRO_PADRAO: FiltroDePedidos = {
  ...FILTRO_DA_LISTA_PADRAO,
  status: null,
  ordem: ORDENACAO_DOS_PEDIDOS.padrao,
};

/** O filtro a partir da URL. Valor que não vale (digitado à mão) volta ao padrão, sem erro. */
export function filtroDaUrl(parametros: URLSearchParams): FiltroDePedidos {
  return {
    ...filtroDaListaDaUrl(parametros),
    status: STATUS_DO_PEDIDO.find((status) => status === parametros.get('status')) ?? null,
    ordem: ordemDaUrl(parametros.get('ordem'), ORDENACAO_DOS_PEDIDOS),
  };
}

/** A URL do filtro, só com o que difere do padrão, para o endereço ficar curto. */
export function parametrosDoFiltro(filtro: FiltroDePedidos): URLSearchParams {
  const parametros = new URLSearchParams();
  if (filtro.status) {
    parametros.set('status', filtro.status);
  }
  if (filtro.busca) {
    parametros.set('busca', filtro.busca);
  }
  if (!ehOrdemPadrao(filtro.ordem, ORDENACAO_DOS_PEDIDOS)) {
    parametros.set('ordem', textoDaOrdem(filtro.ordem));
  }
  if (filtro.pagina !== FILTRO_PADRAO.pagina) {
    parametros.set('pagina', String(filtro.pagina));
  }
  if (filtro.tamanho !== FILTRO_PADRAO.tamanho) {
    parametros.set('tamanho', String(filtro.tamanho));
  }
  return parametros;
}

/** Clicar na coluna já ordenada inverte a direção; numa coluna nova, texto começa de A a Z e número e data do maior. */
export function proximaOrdem(atual: OrdemDosPedidos, campo: CampoDeOrdem): OrdemDosPedidos {
  return proximaOrdemDaLista(atual, campo, ORDENACAO_DOS_PEDIDOS);
}

/** Status ou busca aplicados: a lista vazia é "nada encontrado", e não "nenhum pedido ainda". */
export function temFiltro(filtro: FiltroDePedidos): boolean {
  return filtro.status !== null || filtro.busca !== '';
}
