import { z } from 'zod';

import { http } from '@/shared/api/http';
import type { components } from '@/shared/api/schema';
import { abrirStream, type SituacaoDoStream } from '@/shared/api/sse';
import { ErroDaApi, textoDoErro } from '@/shared/model/erroDaApi';

import type { CampoDeOrdem, FiltroDePedidos } from '../model/filtro';
import {
  type Ambiguidade,
  type CampoDoNovoPedido,
  type FalhaAoCriarPedido,
  MENSAGEM_DE_AMBIGUIDADE,
  type NovoPedido,
} from '../model/novoPedido';
import {
  type MudancaDeStatus,
  type PaginaDePedidos,
  type Pedido,
  type PedidoDetalhado,
  type ResumoDePedidos,
  STATUS_DO_PEDIDO,
} from '../model/pedido';

type PedidoResponse = components['schemas']['PedidoResponse'];
type PedidoDetalhadoResponse = components['schemas']['PedidoDetalhadoResponse'];
type ResumoDePedidosResponse = components['schemas']['ResumoDePedidosResponse'];
type CriarPedidoRequest = components['schemas']['CriarPedidoRequest'];

// As datas da API são ISO 8601 em UTC com o Z no fim.
const dataDaApi = z.iso.datetime();
const status = z.enum(STATUS_DO_PEDIDO);

const esquemaDoPedido = z.object({
  id: z.string(),
  cliente: z.string(),
  produto: z.string(),
  cliente_id: z.string(),
  produto_id: z.string(),
  valor: z.number(),
  status,
  data_criacao: dataDaApi,
}) satisfies z.ZodType<PedidoResponse>;

const esquemaDoPedidoDetalhado = esquemaDoPedido.extend({
  historico: z.array(
    z.object({ status_anterior: status.nullable(), status_novo: status, ocorrido_em: dataDaApi }),
  ),
}) satisfies z.ZodType<PedidoDetalhadoResponse>;

const esquemaDoResumo = z.object({
  pendente: z.number().int(),
  processando: z.number().int(),
  finalizado: z.number().int(),
}) satisfies z.ZodType<ResumoDePedidosResponse>;

// Os totais da lista vêm nos headers (docs/API.md, "Paginação das listas").
const inteiroDoHeader = z.string().regex(/^\d+$/).transform(Number);

const esquemaDoAmbiguo = z.discriminatedUnion('campo', [
  z.object({
    campo: z.literal('cliente'),
    candidatos: z.array(
      z.object({
        id: z.string(),
        nome: z.string(),
        email: z.string().nullable(),
        criado_em: dataDaApi,
      }),
    ),
  }),
  z.object({
    campo: z.literal('produto'),
    candidatos: z.array(
      z.object({ id: z.string(), nome: z.string(), preco: z.number(), criado_em: dataDaApi }),
    ),
  }),
]);

// O evento `status` do stream (docs/API.md, "Tempo real"). Campos a mais são ignorados.
const esquemaDaMudanca = z.object({
  pedido_id: z.string(),
  status_anterior: status.nullable(),
  status_novo: status,
  ocorrido_em: dataDaApi,
  cliente_nome: z.string(),
  produto_nome: z.string(),
});

const CAMPO_DA_ORDEM_NA_API: Record<CampoDeOrdem, string> = {
  data: 'data_criacao',
  valor: 'valor',
  cliente: 'cliente',
  produto: 'produto',
};

export function pedidoDeDto(dto: z.infer<typeof esquemaDoPedido>): Pedido {
  return {
    id: dto.id,
    cliente: dto.cliente,
    produto: dto.produto,
    clienteId: dto.cliente_id,
    produtoId: dto.produto_id,
    valor: dto.valor,
    status: dto.status,
    dataCriacao: new Date(dto.data_criacao),
  };
}

function pedidoDetalhadoDeDto(dto: z.infer<typeof esquemaDoPedidoDetalhado>): PedidoDetalhado {
  return {
    ...pedidoDeDto(dto),
    historico: dto.historico.map((alteracao) => ({
      statusAnterior: alteracao.status_anterior,
      statusNovo: alteracao.status_novo,
      ocorridoEm: new Date(alteracao.ocorrido_em),
    })),
  };
}

/**
 * O corpo do POST: o cadastro escolhido na lista vai pelo id, e o texto digitado vai como nome, para a
 * API usar o cadastro com esse nome ou cadastrar um novo. Nunca os dois.
 */
export function corpoDoNovoPedido(dados: NovoPedido): CriarPedidoRequest {
  return {
    ...(dados.cliente.tipo === 'existente'
      ? { cliente_id: dados.cliente.id }
      : { cliente: dados.cliente.nome }),
    ...(dados.produto.tipo === 'existente'
      ? { produto_id: dados.produto.id }
      : { produto: dados.produto.nome }),
    valor: dados.valor,
  };
}

export function caminhoDaLista(filtro: FiltroDePedidos): string {
  const parametros = new URLSearchParams({
    pagina: String(filtro.pagina),
    tamanho: String(filtro.tamanho),
    ordem: `${CAMPO_DA_ORDEM_NA_API[filtro.ordem.campo]}:${filtro.ordem.direcao}`,
  });
  if (filtro.status) {
    parametros.set('status', filtro.status);
  }
  if (filtro.busca) {
    parametros.set('busca', filtro.busca);
  }
  return `/orders?${parametros.toString()}`;
}

export function paginaDaResposta(corpo: unknown, cabecalhos: Headers): PaginaDePedidos {
  return {
    pedidos: z.array(esquemaDoPedido).parse(corpo).map(pedidoDeDto),
    total: inteiroDoHeader.parse(cabecalhos.get('X-Total-Count')),
    pagina: inteiroDoHeader.parse(cabecalhos.get('X-Pagina')),
    tamanho: inteiroDoHeader.parse(cabecalhos.get('X-Tamanho')),
  };
}

function ambiguidadeDoCorpo(corpo: unknown): Ambiguidade | null {
  const lido = esquemaDoAmbiguo.safeParse(corpo);
  if (!lido.success) {
    return null;
  }
  if (lido.data.campo === 'cliente') {
    return {
      campo: 'cliente',
      candidatos: lido.data.candidatos.map(({ criado_em, ...cliente }) => ({
        ...cliente,
        criadoEm: new Date(criado_em),
      })),
    };
  }
  return {
    campo: 'produto',
    candidatos: lido.data.candidatos.map(({ criado_em, ...produto }) => ({
      ...produto,
      criadoEm: new Date(criado_em),
    })),
  };
}

// O erro da forma (as duas ou nenhuma) sai no campo de texto; o de id, se vier, é do mesmo campo.
const CAMPO_DO_ERRO: Record<string, CampoDoNovoPedido> = {
  cliente: 'cliente',
  cliente_id: 'cliente',
  produto: 'produto',
  produto_id: 'produto',
  valor: 'valor',
};

const CODIGOS_DO_CAMPO: Record<string, CampoDoNovoPedido> = {
  'cliente.nao_encontrado': 'cliente',
  'produto.nao_encontrado': 'produto',
};

/** Traduz a falha do POST para a tela: cada erro no campo dele, os candidatos e o erro geral. */
export function falhaAoCriar(erro: unknown): FalhaAoCriarPedido {
  const falha: FalhaAoCriarPedido = { erros: {}, ambiguidade: null, geral: null };
  if (!(erro instanceof ErroDaApi)) {
    return { ...falha, geral: textoDoErro(erro) };
  }
  const ambiguidade = erro.status === 422 ? ambiguidadeDoCorpo(erro.corpo) : null;
  if (ambiguidade) {
    return {
      ...falha,
      ambiguidade,
      erros: { [ambiguidade.campo]: MENSAGEM_DE_AMBIGUIDADE[ambiguidade.campo] },
    };
  }
  const campoDoCodigo = erro.codigo ? CODIGOS_DO_CAMPO[erro.codigo] : undefined;
  if (campoDoCodigo) {
    return { ...falha, erros: { [campoDoCodigo]: erro.titulo } };
  }
  for (const [campoDoJson, mensagens] of Object.entries(erro.erros)) {
    const campo = CAMPO_DO_ERRO[campoDoJson];
    const mensagem = mensagens[0];
    if (campo && mensagem && !falha.erros[campo]) {
      falha.erros[campo] = mensagem;
    }
  }
  return Object.keys(falha.erros).length > 0 ? falha : { ...falha, geral: textoDoErro(erro) };
}

/** O evento `status` do stream no formato da tela. Evento fora do formato é ignorado (nulo). */
export function mudancaDoEvento(dados: string): MudancaDeStatus | null {
  let json: unknown;
  try {
    json = JSON.parse(dados);
  } catch {
    return null;
  }
  const lido = esquemaDaMudanca.safeParse(json);
  if (!lido.success) {
    return null;
  }
  return {
    pedidoId: lido.data.pedido_id,
    statusAnterior: lido.data.status_anterior,
    statusNovo: lido.data.status_novo,
    ocorridoEm: new Date(lido.data.ocorrido_em),
    cliente: lido.data.cliente_nome,
    produto: lido.data.produto_nome,
  };
}

export interface OuvintesDoTempoReal {
  aoMudarSituacao: (situacao: SituacaoDoStream) => void;
  aoMudarStatus: (mudanca: MudancaDeStatus) => void;
}

export const pedidosApi = {
  async listar(filtro: FiltroDePedidos): Promise<PaginaDePedidos> {
    const { corpo, cabecalhos } = await http.getComCabecalhos(caminhoDaLista(filtro));
    return paginaDaResposta(corpo, cabecalhos);
  },

  async obter(id: string): Promise<PedidoDetalhado> {
    const corpo = await http.get(`/orders/${encodeURIComponent(id)}`);
    return pedidoDetalhadoDeDto(esquemaDoPedidoDetalhado.parse(corpo));
  },

  async resumir(): Promise<ResumoDePedidos> {
    const dto = esquemaDoResumo.parse(await http.get('/orders/summary'));
    return { Pendente: dto.pendente, Processando: dto.processando, Finalizado: dto.finalizado };
  },

  /** A mesma chave em todo reenvio: duplo clique ou nova tentativa não criam pedido duplicado. */
  async criar(dados: NovoPedido, chaveDeIdempotencia: string): Promise<Pedido> {
    const corpo = await http.post('/orders', corpoDoNovoPedido(dados), { chaveDeIdempotencia });
    return pedidoDeDto(esquemaDoPedido.parse(corpo));
  },

  /** Abre o stream de mudanças de status da conta. Devolve a função que fecha. */
  acompanhar(ouvintes: OuvintesDoTempoReal): () => void {
    return abrirStream('/orders/stream', {
      aoMudarSituacao: ouvintes.aoMudarSituacao,
      aoEvento: (tipo, dados) => {
        const mudanca = tipo === 'status' ? mudancaDoEvento(dados) : null;
        if (mudanca) {
          ouvintes.aoMudarStatus(mudanca);
        }
      },
    });
  },
};
