// A ordem de uma lista mora na URL como campo:direcao, com os nomes de campo da tela. Cada lista diz
// quais colunas ordenam, a ordem padrão e como a API chama cada campo.

export type DirecaoDeOrdem = 'asc' | 'desc';

export interface OrdemDaLista<C extends string> {
  campo: C;
  direcao: DirecaoDeOrdem;
}

/** As colunas ordenáveis de uma lista, a ordem sem escolha e a direção em que cada coluna começa. */
export interface OrdenacaoDaLista<C extends string> {
  campos: readonly C[];
  padrao: OrdemDaLista<C>;
  /** Texto começa de A a Z; número e data, do maior. */
  direcaoInicial: Record<C, DirecaoDeOrdem>;
}

/** A ordem a partir do texto da URL. Campo ou direção que não vale (digitado à mão) volta ao padrão. */
export function ordemDaUrl<C extends string>(
  texto: string | null,
  ordenacao: OrdenacaoDaLista<C>,
): OrdemDaLista<C> {
  const [campo, direcao] = (texto ?? '').split(':');
  const campoValido = ordenacao.campos.find((candidato) => candidato === campo);
  if (!campoValido || (direcao !== 'asc' && direcao !== 'desc')) {
    return ordenacao.padrao;
  }
  return { campo: campoValido, direcao };
}

export function ehOrdemPadrao<C extends string>(
  ordem: OrdemDaLista<C>,
  ordenacao: OrdenacaoDaLista<C>,
): boolean {
  return ordem.campo === ordenacao.padrao.campo && ordem.direcao === ordenacao.padrao.direcao;
}

/** O texto campo:direcao, com o campo pelo nome da tela ou, recebidos os nomes, pelo da API. */
export function textoDaOrdem<C extends string>(
  { campo, direcao }: OrdemDaLista<C>,
  nomes?: Record<C, string>,
): string {
  return `${nomes ? nomes[campo] : campo}:${direcao}`;
}

/** Clicar na coluna já ordenada inverte a direção; numa coluna nova, ela começa na direção dela. */
export function proximaOrdemDaLista<C extends string>(
  atual: OrdemDaLista<C>,
  campo: C,
  ordenacao: OrdenacaoDaLista<C>,
): OrdemDaLista<C> {
  if (atual.campo === campo) {
    return { campo, direcao: atual.direcao === 'asc' ? 'desc' : 'asc' };
  }
  return { campo, direcao: ordenacao.direcaoInicial[campo] };
}
