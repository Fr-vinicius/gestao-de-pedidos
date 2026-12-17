import {
  ehOrdemPadrao,
  type OrdemDaLista,
  type OrdenacaoDaLista,
  ordemDaUrl,
  textoDaOrdem,
} from './ordemDaLista';

// A busca, a ordem e a página de uma lista moram na URL: voltar, recarregar e compartilhar o endereço
// mantêm a lista como estava.

export interface FiltroDaLista {
  busca: string;
  pagina: number;
  tamanho: number;
}

/** O filtro de uma lista com colunas ordenáveis. */
export interface FiltroOrdenado<C extends string> extends FiltroDaLista {
  ordem: OrdemDaLista<C>;
}

/** Uma página de uma lista da API, com os totais que vêm nos headers. */
export interface PaginaDaLista<T> {
  itens: T[];
  total: number;
  pagina: number;
  tamanho: number;
}

// As faixas da API (docs/API.md, "Paginação das listas"); a tela mostra 20 por página.
const TAMANHO_MAXIMO = 100;
const PAGINA_MAXIMA = 100_000;

export const FILTRO_DA_LISTA_PADRAO: FiltroDaLista = { busca: '', pagina: 1, tamanho: 20 };

function inteiroNaFaixa(texto: string | null, minimo: number, maximo: number): number | null {
  if (texto === null || !/^\d+$/.test(texto)) {
    return null;
  }
  const numero = Number(texto);
  return numero >= minimo && numero <= maximo ? numero : null;
}

/** Busca, página e tamanho a partir da URL. Valor que não vale (digitado à mão) volta ao padrão. */
export function filtroDaListaDaUrl(parametros: URLSearchParams): FiltroDaLista {
  return {
    busca: (parametros.get('busca') ?? '').trim(),
    pagina:
      inteiroNaFaixa(parametros.get('pagina'), 1, PAGINA_MAXIMA) ?? FILTRO_DA_LISTA_PADRAO.pagina,
    tamanho:
      inteiroNaFaixa(parametros.get('tamanho'), 1, TAMANHO_MAXIMO) ??
      FILTRO_DA_LISTA_PADRAO.tamanho,
  };
}

/** A URL do filtro, só com o que difere do padrão, para o endereço ficar curto. */
export function parametrosDaLista(filtro: FiltroDaLista): URLSearchParams {
  const parametros = new URLSearchParams();
  if (filtro.busca) {
    parametros.set('busca', filtro.busca);
  }
  if (filtro.pagina !== FILTRO_DA_LISTA_PADRAO.pagina) {
    parametros.set('pagina', String(filtro.pagina));
  }
  if (filtro.tamanho !== FILTRO_DA_LISTA_PADRAO.tamanho) {
    parametros.set('tamanho', String(filtro.tamanho));
  }
  return parametros;
}

/** Busca, ordem, página e tamanho a partir da URL. Valor que não vale volta ao padrão. */
export function filtroOrdenadoDaUrl<C extends string>(
  parametros: URLSearchParams,
  ordenacao: OrdenacaoDaLista<C>,
): FiltroOrdenado<C> {
  return {
    ...filtroDaListaDaUrl(parametros),
    ordem: ordemDaUrl(parametros.get('ordem'), ordenacao),
  };
}

/** A URL do filtro ordenado, só com o que difere do padrão. A ordem entra depois da busca. */
export function parametrosDaListaOrdenada<C extends string>(
  filtro: FiltroOrdenado<C>,
  ordenacao: OrdenacaoDaLista<C>,
): URLSearchParams {
  const parametros = new URLSearchParams();
  if (filtro.busca) {
    parametros.set('busca', filtro.busca);
  }
  if (!ehOrdemPadrao(filtro.ordem, ordenacao)) {
    parametros.set('ordem', textoDaOrdem(filtro.ordem));
  }
  for (const [nome, valor] of parametrosDaLista({ ...filtro, busca: '' })) {
    parametros.set(nome, valor);
  }
  return parametros;
}

/** A última página que tem item: depois de excluir o último item da última página, a lista volta a ela. */
export function ultimaPagina(total: number, tamanho: number): number {
  return Math.max(1, Math.ceil(total / tamanho));
}
