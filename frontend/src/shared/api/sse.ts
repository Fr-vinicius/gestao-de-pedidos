import { fetchEventSource } from '@microsoft/fetch-event-source';

import { ErroDaApi } from '@/shared/model/erroDaApi';

import { BASE_DA_API, renovarSessao, tokenDaSessao } from './http';

/** aberto: o servidor respondeu 200 e os eventos chegam. caido: sem conexão, tentando de novo. */
export type SituacaoDoStream = 'aberto' | 'caido';

export interface OuvintesDoStream {
  aoMudarSituacao: (situacao: SituacaoDoStream) => void;
  /** Evento com nome (`event:`). Comentários de keep-alive não chegam aqui. */
  aoEvento: (tipo: string, dados: string) => void;
}

/** Espera antes de cada nova tentativa depois de uma queda: cresce até 15 segundos e fica nisso. */
export const ESPERAS_DA_RECONEXAO_MS = [1000, 2000, 4000, 8000, 15000] as const;

// Stream que o servidor fecha logo depois de abrir não é o fim normal (token vencido depois de
// minutos de uso): reconectar na hora viraria um laço de renovações.
const DURACAO_MINIMA_DE_UM_STREAM_MS = 5000;

type FimDaConexao = 'encerrado' | 'nao-autorizado' | 'falhou' | 'parado';
type FimDaRenovacao = 'renovada' | 'sem-sessao' | 'falhou';

class RespostaRecusada extends Error {
  readonly status: number;

  constructor(status: number) {
    super(`Stream recusado com o status ${status}.`);
    this.status = status;
  }
}

async function renovar(): Promise<FimDaRenovacao> {
  try {
    await renovarSessao();
    return 'renovada';
  } catch (erro) {
    // Renovação recusada: o http.ts já avisou a perda da sessão, e a tela volta ao login.
    return erro instanceof ErroDaApi && erro.status === 401 ? 'sem-sessao' : 'falhou';
  }
}

function esperar(ms: number, parada: AbortSignal): Promise<void> {
  return new Promise((resolver) => {
    const relogio = setTimeout(resolver, ms);
    parada.addEventListener('abort', () => {
      clearTimeout(relogio);
      resolver();
    });
  });
}

/**
 * Mantém um stream de Server-Sent Events com o access token da sessão. O EventSource do navegador
 * não envia o header Authorization, por isso a leitura é por fetch.
 *
 * - Fim normal (o token venceu, o servidor encerrou): renova a sessão e reconecta sem aviso.
 * - 401 ao abrir: renova uma vez e reconecta sem aviso.
 * - Rede, 429, erro do servidor ou renovação sem resposta: avisa a queda e tenta de novo com espera
 *   crescente, até abrir.
 *
 * Devolve a função que fecha o stream de vez.
 */
export function abrirStream(caminho: string, ouvintes: OuvintesDoStream): () => void {
  const parada = new AbortController();

  async function conectar(): Promise<{ fim: FimDaConexao; durouMs: number }> {
    const token = tokenDaSessao();
    if (!token) {
      return { fim: 'nao-autorizado', durouMs: 0 };
    }
    let abertoEm: number | null = null;
    const duracao = () => (abertoEm === null ? 0 : Date.now() - abertoEm);
    try {
      await fetchEventSource(`${BASE_DA_API}${caminho}`, {
        signal: parada.signal,
        headers: { accept: 'text/event-stream', Authorization: `Bearer ${token}` },
        // A biblioteca fecha o stream quando a aba fica oculta e reabre ao voltar; um stream só,
        // aberto o tempo todo, é mais simples e não perde eventos.
        openWhenHidden: true,
        fetch: (entrada, inicio) => fetch(entrada, inicio),
        onopen: async (resposta) => {
          if (!resposta.ok) {
            throw new RespostaRecusada(resposta.status);
          }
          abertoEm = Date.now();
          ouvintes.aoMudarSituacao('aberto');
        },
        onmessage: (mensagem) => {
          if (mensagem.event) {
            ouvintes.aoEvento(mensagem.event, mensagem.data);
          }
        },
        // A reconexão é decidida aqui fora, e não pela biblioteca.
        onerror: (erro: unknown) => {
          throw erro;
        },
      });
    } catch (erro) {
      if (parada.signal.aborted) {
        return { fim: 'parado', durouMs: duracao() };
      }
      if (erro instanceof RespostaRecusada) {
        return { fim: erro.status === 401 ? 'nao-autorizado' : 'falhou', durouMs: 0 };
      }
      // Caiu no meio da leitura: estava aberto, então é tratado como o fim do stream.
      return { fim: abertoEm === null ? 'falhou' : 'encerrado', durouMs: duracao() };
    }
    return { fim: parada.signal.aborted ? 'parado' : 'encerrado', durouMs: duracao() };
  }

  async function manter(): Promise<void> {
    let quedas = 0;
    let renovouSemAbrir = false;

    while (!parada.signal.aborted) {
      const { fim, durouMs } = await conectar();
      if (fim === 'parado') {
        return;
      }
      if (fim === 'encerrado') {
        renovouSemAbrir = false;
        if (durouMs >= DURACAO_MINIMA_DE_UM_STREAM_MS) {
          quedas = 0;
        }
      }
      if (fim === 'encerrado' || (fim === 'nao-autorizado' && !renovouSemAbrir)) {
        renovouSemAbrir = true;
        const renovacao = await renovar();
        if (renovacao === 'sem-sessao' || parada.signal.aborted) {
          return;
        }
        if (
          renovacao === 'renovada' &&
          (fim !== 'encerrado' || durouMs >= DURACAO_MINIMA_DE_UM_STREAM_MS)
        ) {
          continue;
        }
      }
      ouvintes.aoMudarSituacao('caido');
      const indice = Math.min(quedas, ESPERAS_DA_RECONEXAO_MS.length - 1);
      await esperar(ESPERAS_DA_RECONEXAO_MS[indice] ?? 0, parada.signal);
      quedas += 1;
    }
  }

  void manter();
  return () => parada.abort();
}
