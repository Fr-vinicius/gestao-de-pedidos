export type ErrosPorCampo = Readonly<Record<string, readonly string[]>>;

export interface DadosDoErroDaApi {
  /** Status HTTP da resposta; 0 quando a requisição nem chegou ao servidor. */
  status: number;
  titulo: string;
  codigo?: string | null;
  erros?: ErrosPorCampo;
  traceId?: string | null;
  esperarSegundos?: number | null;
  /** O corpo do ProblemDetails como chegou: a funcionalidade lê nele os campos próprios do erro. */
  corpo?: unknown;
}

/** Toda falha de uma chamada à API, inclusive a falta de conexão, chega à tela neste formato. */
export class ErroDaApi extends Error {
  readonly status: number;
  readonly codigo: string | null;
  readonly erros: ErrosPorCampo;
  readonly traceId: string | null;
  readonly esperarSegundos: number | null;
  readonly corpo: unknown;

  constructor(dados: DadosDoErroDaApi) {
    super(dados.titulo);
    this.name = 'ErroDaApi';
    this.status = dados.status;
    this.codigo = dados.codigo ?? null;
    this.erros = dados.erros ?? {};
    this.traceId = dados.traceId ?? null;
    this.esperarSegundos = dados.esperarSegundos ?? null;
    this.corpo = dados.corpo ?? null;
  }

  get titulo(): string {
    return this.message;
  }

  get semConexao(): boolean {
    return this.status === 0;
  }

  /** Cópia com outros erros por campo: a funcionalidade traduz o nome do JSON para o do formulário. */
  comErros(erros: ErrosPorCampo): ErroDaApi {
    return new ErroDaApi({
      status: this.status,
      titulo: this.titulo,
      codigo: this.codigo,
      erros,
      traceId: this.traceId,
      esperarSegundos: this.esperarSegundos,
      corpo: this.corpo,
    });
  }
}

export const TEXTO_DE_ERRO_INESPERADO = 'Erro inesperado. Tentar novamente em instantes.';

/** O texto que a tela mostra para uma falha qualquer, com o tempo de espera quando a API informa. */
export function textoDoErro(erro: unknown): string {
  if (!(erro instanceof ErroDaApi)) {
    return TEXTO_DE_ERRO_INESPERADO;
  }
  if (erro.esperarSegundos === null) {
    return erro.titulo;
  }
  const unidade = erro.esperarSegundos === 1 ? 'segundo' : 'segundos';
  return `${erro.titulo} Tempo de espera: ${erro.esperarSegundos} ${unidade}.`;
}

/** O recurso não existe mais (ou é de outra conta): quem mostra a lista precisa recarregá-la. */
export function ehNaoEncontrado(erro: unknown): boolean {
  return erro instanceof ErroDaApi && erro.status === 404;
}

/** Por que o envio de um formulário falhou, no formato da tela: erro em cada campo e erro geral. */
export interface FalhaDoFormulario<C extends string> {
  erros: Partial<Record<C, string>>;
  geral: string | null;
}

/**
 * Traduz a falha do envio: cada erro de validação da API vai para o campo do formulário que tem o nome
 * do JSON, a primeira mensagem de cada um. Sem erro de campo conhecido, o texto do erro é o geral.
 */
export function falhaDoFormulario<C extends string>(
  erro: unknown,
  campos: readonly C[],
): FalhaDoFormulario<C> {
  const erros: Partial<Record<C, string>> = {};
  if (erro instanceof ErroDaApi) {
    for (const campo of campos) {
      const mensagem = erro.erros[campo]?.[0];
      if (mensagem) {
        erros[campo] = mensagem;
      }
    }
  }
  return Object.keys(erros).length > 0
    ? { erros, geral: null }
    : { erros, geral: textoDoErro(erro) };
}
