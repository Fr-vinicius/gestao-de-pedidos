import { STATUS_DO_PEDIDO, type StatusDoPedido } from './pedido';

// Os filtros da lista moram na URL: voltar, recarregar e compartilhar o endereço mantêm a lista.

export const CAMPOS_DE_ORDEM = ['data', 'valor', 'cliente', 'produto'] as const;
export type CampoDeOrdem = (typeof CAMPOS_DE_ORDEM)[number];
export type DirecaoDeOrdem = 'asc' | 'desc';

export interface OrdemDosPedidos {
  campo: CampoDeOrdem;
  direcao: DirecaoDeOrdem;
}

export interface FiltroDePedidos {
  status: StatusDoPedido | null;
  busca: string;
  ordem: OrdemDosPedidos;
  pagina: number;
  tamanho: number;
}

const TAMANHO_PADRAO = 20;
const TAMANHO_MAXIMO = 100;
const PAGINA_MAXIMA = 100_000;

export const FILTRO_PADRAO: FiltroDePedidos = {
  status: null,
  busca: '',
  ordem: { campo: 'data', direcao: 'desc' },
  pagina: 1,
  tamanho: TAMANHO_PADRAO,
};

function inteiroNaFaixa(texto: string | null, minimo: number, maximo: number): number | null {
  if (texto === null || !/^\d+$/.test(texto)) {
    return null;
  }
  const numero = Number(texto);
  return numero >= minimo && numero <= maximo ? numero : null;
}

function ordemDoTexto(texto: string | null): OrdemDosPedidos {
  const [campo, direcao] = (texto ?? '').split(':');
  const campoValido = CAMPOS_DE_ORDEM.find((candidato) => candidato === campo);
  if (!campoValido || (direcao !== 'asc' && direcao !== 'desc')) {
    return FILTRO_PADRAO.ordem;
  }
  return { campo: campoValido, direcao };
}

/** O filtro a partir da URL. Valor que não vale (digitado à mão) volta ao padrão, sem erro. */
export function filtroDaUrl(parametros: URLSearchParams): FiltroDePedidos {
  return {
    status: STATUS_DO_PEDIDO.find((status) => status === parametros.get('status')) ?? null,
    busca: (parametros.get('busca') ?? '').trim(),
    ordem: ordemDoTexto(parametros.get('ordem')),
    pagina: inteiroNaFaixa(parametros.get('pagina'), 1, PAGINA_MAXIMA) ?? FILTRO_PADRAO.pagina,
    tamanho: inteiroNaFaixa(parametros.get('tamanho'), 1, TAMANHO_MAXIMO) ?? FILTRO_PADRAO.tamanho,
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
  const { campo, direcao } = filtro.ordem;
  if (campo !== FILTRO_PADRAO.ordem.campo || direcao !== FILTRO_PADRAO.ordem.direcao) {
    parametros.set('ordem', `${campo}:${direcao}`);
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
  if (atual.campo === campo) {
    return { campo, direcao: atual.direcao === 'asc' ? 'desc' : 'asc' };
  }
  return { campo, direcao: campo === 'cliente' || campo === 'produto' ? 'asc' : 'desc' };
}

/** Status ou busca aplicados: a lista vazia é "nada encontrado", e não "nenhum pedido ainda". */
export function temFiltro(filtro: FiltroDePedidos): boolean {
  return filtro.status !== null || filtro.busca !== '';
}
