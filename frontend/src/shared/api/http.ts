import { z } from 'zod';

import { ErroDaApi, TEXTO_DE_ERRO_INESPERADO } from '@/shared/model/erroDaApi';

// No navegador a API fica sob /api na mesma origem: o Vite (desenvolvimento) e o Nginx (compose)
// repassam para ela. Assim o cookie do refresh é primário e não há CORS.
export const BASE_DA_API = '/api';
const CAMINHO_DA_RENOVACAO = '/auth/refresh';

export const TEXTO_SEM_CONEXAO =
  'Sem conexão com o servidor. Conferir a conexão e tentar novamente.';

const esquemaDoProblema = z.looseObject({
  title: z.string().nullish(),
  codigo: z.string().nullish(),
  trace_id: z.string().nullish(),
  errors: z.record(z.string(), z.array(z.string())).nullish(),
});

const esquemaDaSessao = z.looseObject({ access_token: z.string().min(1) });

// O access token vive só aqui, na memória da aba. Nunca vai para localStorage nem cookie legível.
let tokenDeAcesso: string | null = null;
let renovacaoEmAndamento: Promise<void> | null = null;
const ouvintesDaSessaoPerdida = new Set<() => void>();

/** Guarda o token que veio no corpo do login, do cadastro ou da renovação. */
export function iniciarSessao(corpo: unknown): void {
  tokenDeAcesso = esquemaDaSessao.parse(corpo).access_token;
}

export function encerrarSessao(): void {
  tokenDeAcesso = null;
}

/**
 * O token da sessão, para quem abre conexão fora deste cliente: o leitor de SSE (sse.ts), que precisa
 * do fetch com stream e cuida da própria reconexão.
 */
export function tokenDaSessao(): string | null {
  return tokenDeAcesso;
}

/** Avisa quando a renovação é recusada: a sessão acabou e a tela precisa voltar ao login. */
export function aoPerderSessao(ouvinte: () => void): () => void {
  ouvintesDaSessaoPerdida.add(ouvinte);
  return () => ouvintesDaSessaoPerdida.delete(ouvinte);
}

/**
 * Troca o cookie de refresh por um access token novo. Chamadas simultâneas esperam a mesma
 * renovação: duas renovações ao mesmo tempo com o mesmo cookie derrubam a sessão no backend.
 */
export function renovarSessao(): Promise<void> {
  renovacaoEmAndamento ??= emFilaEntreAbas(renovar).finally(() => {
    renovacaoEmAndamento = null;
  });
  return renovacaoEmAndamento;
}

// As abas da mesma origem dividem o cookie, mas não a memória: a trava do navegador põe as
// renovações de abas diferentes em fila, e cada uma usa o cookie que a anterior deixou.
const TRAVA_DA_RENOVACAO = 'gestao-de-pedidos:renovacao-de-sessao';

async function emFilaEntreAbas(acao: () => Promise<void>): Promise<void> {
  // Sem a API de travas (navegador antigo, jsdom), vale só a fila dentro da aba.
  if (!('locks' in navigator)) {
    return acao();
  }
  await navigator.locks.request(TRAVA_DA_RENOVACAO, acao);
}

async function renovar(): Promise<void> {
  const resposta = await enviar('POST', CAMINHO_DA_RENOVACAO, {
    autenticada: false,
    manterAoSair: true,
  });
  if (resposta.ok) {
    iniciarSessao(await resposta.json());
    return;
  }
  const erro = await erroDaResposta(resposta);
  if (erro.status === 401) {
    perderSessao();
  }
  throw erro;
}

function perderSessao(): void {
  tokenDeAcesso = null;
  ouvintesDaSessaoPerdida.forEach((ouvinte) => ouvinte());
}

interface Opcoes {
  /** Padrão: true. Rotas públicas (login, cadastro) não levam token nem tentam renovar. */
  autenticada?: boolean;
  /** Vai no header Idempotency-Key dos POSTs que criam. Quem chama reaproveita a chave no reenvio. */
  chaveDeIdempotencia?: string;
}

interface OpcoesDeEnvio extends Opcoes {
  corpo?: unknown;
  /**
   * A renovação continua mesmo se a página sair (F5, troca de endereço). Cancelada no meio, o
   * servidor já teria trocado o refresh token sem o navegador receber o cookie novo, e a próxima
   * renovação, com o cookie antigo, derrubaria a sessão como reuso.
   */
  manterAoSair?: boolean;
}

async function enviar(metodo: string, caminho: string, opcoes: OpcoesDeEnvio): Promise<Response> {
  const cabecalhos = new Headers({ Accept: 'application/json' });
  if (opcoes.corpo !== undefined) {
    cabecalhos.set('Content-Type', 'application/json');
  }
  if ((opcoes.autenticada ?? true) && tokenDeAcesso) {
    cabecalhos.set('Authorization', `Bearer ${tokenDeAcesso}`);
  }
  if (opcoes.chaveDeIdempotencia) {
    cabecalhos.set('Idempotency-Key', opcoes.chaveDeIdempotencia);
  }

  try {
    return await fetch(`${BASE_DA_API}${caminho}`, {
      method: metodo,
      headers: cabecalhos,
      body: opcoes.corpo === undefined ? undefined : JSON.stringify(opcoes.corpo),
      credentials: 'include',
      keepalive: opcoes.manterAoSair ?? false,
    });
  } catch {
    // O fetch só rejeita quando não houve resposta: rede fora ou servidor fora.
    throw new ErroDaApi({ status: 0, titulo: TEXTO_SEM_CONEXAO });
  }
}

async function erroDaResposta(resposta: Response): Promise<ErroDaApi> {
  const corpo: unknown = await resposta.json().catch(() => null);
  const problema = esquemaDoProblema.safeParse(corpo);
  const dados = problema.success ? problema.data : null;

  return new ErroDaApi({
    status: resposta.status,
    titulo: dados?.title ?? TEXTO_DE_ERRO_INESPERADO,
    codigo: dados?.codigo,
    erros: dados?.errors ?? {},
    traceId: dados?.trace_id,
    esperarSegundos: segundosDeEspera(resposta.headers.get('Retry-After')),
    corpo,
  });
}

function segundosDeEspera(valor: string | null): number | null {
  if (valor === null || !/^\d+$/.test(valor.trim())) {
    return null;
  }
  return Number(valor.trim());
}

/** O corpo, ainda sem formato conferido, e os headers da resposta (os totais das listas vêm neles). */
export interface RespostaDaApi {
  corpo: unknown;
  cabecalhos: Headers;
}

async function requisitar(
  metodo: string,
  caminho: string,
  opcoes: OpcoesDeEnvio,
): Promise<RespostaDaApi> {
  const autenticada = opcoes.autenticada ?? true;
  const tokenUsado = tokenDeAcesso;
  let resposta = await enviar(metodo, caminho, opcoes);

  if (resposta.status === 401 && autenticada) {
    // Se outra chamada já renovou o token enquanto esta estava no ar, basta repetir com o novo.
    if (tokenDeAcesso === tokenUsado || tokenDeAcesso === null) {
      await renovarSessao();
    }
    resposta = await enviar(metodo, caminho, opcoes);
    // Token recém-renovado e recusado de novo: o usuário não vale mais para a conta.
    if (resposta.status === 401) {
      perderSessao();
    }
  }

  if (!resposta.ok) {
    throw await erroDaResposta(resposta);
  }
  if (resposta.status === 204) {
    return { corpo: undefined, cabecalhos: resposta.headers };
  }
  return { corpo: await resposta.json(), cabecalhos: resposta.headers };
}

const soOCorpo = async (resposta: Promise<RespostaDaApi>) => (await resposta).corpo;

/** Cliente HTTP da aplicação. Devolve o corpo como `unknown`: quem chama valida o formato. */
export const http = {
  get: (caminho: string, opcoes: Opcoes = {}) => soOCorpo(requisitar('GET', caminho, opcoes)),
  /** GET que devolve também os headers: as listas paginadas trazem os totais neles. */
  getComCabecalhos: (caminho: string, opcoes: Opcoes = {}) => requisitar('GET', caminho, opcoes),
  post: (caminho: string, corpo?: unknown, opcoes: Opcoes = {}) =>
    soOCorpo(requisitar('POST', caminho, { ...opcoes, corpo })),
  put: (caminho: string, corpo: unknown, opcoes: Opcoes = {}) =>
    soOCorpo(requisitar('PUT', caminho, { ...opcoes, corpo })),
  delete: async (caminho: string, opcoes: Opcoes = {}): Promise<void> => {
    await requisitar('DELETE', caminho, opcoes);
  },
};

// Os totais das listas vêm nos headers (docs/API.md, "Paginação das listas").
const inteiroDoHeader = z.string().regex(/^\d+$/).transform(Number);

export interface TotaisDaLista {
  total: number;
  pagina: number;
  tamanho: number;
}

/** Os totais de uma lista paginada, lidos dos headers. Header ausente ou fora do formato é recusado. */
export function totaisDaLista(cabecalhos: Headers): TotaisDaLista {
  return {
    total: inteiroDoHeader.parse(cabecalhos.get('X-Total-Count')),
    pagina: inteiroDoHeader.parse(cabecalhos.get('X-Pagina')),
    tamanho: inteiroDoHeader.parse(cabecalhos.get('X-Tamanho')),
  };
}
