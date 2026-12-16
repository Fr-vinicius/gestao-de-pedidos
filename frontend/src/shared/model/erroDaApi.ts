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
