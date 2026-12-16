// O pedido como a tela o conhece: camelCase, datas em Date, status como tipo fechado.

export const STATUS_DO_PEDIDO = ['Pendente', 'Processando', 'Finalizado'] as const;
export type StatusDoPedido = (typeof STATUS_DO_PEDIDO)[number];

export interface Pedido {
  id: string;
  cliente: string;
  produto: string;
  clienteId: string;
  produtoId: string;
  valor: number;
  status: StatusDoPedido;
  dataCriacao: Date;
}

export interface AlteracaoDeStatus {
  statusAnterior: StatusDoPedido | null;
  statusNovo: StatusDoPedido;
  ocorridoEm: Date;
}

export interface PedidoDetalhado extends Pedido {
  historico: AlteracaoDeStatus[];
}

export type ResumoDePedidos = Record<StatusDoPedido, number>;

export interface PaginaDePedidos {
  pedidos: Pedido[];
  total: number;
  pagina: number;
  tamanho: number;
}

/** O aviso de tempo real: um pedido da conta mudou de status. */
export interface MudancaDeStatus {
  pedidoId: string;
  statusAnterior: StatusDoPedido | null;
  statusNovo: StatusDoPedido;
  ocorridoEm: Date;
  cliente: string;
  produto: string;
}

/**
 * O número curto que a tela mostra (#A1B2C3): os 6 últimos caracteres hexadecimais do id, em
 * maiúsculas. Não é campo da API; esta é a única função que o calcula.
 */
export function numeroDoPedido(id: string): string {
  return `#${id
    .replace(/[^0-9a-f]/gi, '')
    .slice(-6)
    .toUpperCase()}`;
}

/** O tom de cada status, nos selos, nos cards e nos avisos. O texto sempre acompanha. */
export const TOM_DO_STATUS = {
  Pendente: 'warning',
  Processando: 'accent',
  Finalizado: 'success',
} as const satisfies Record<StatusDoPedido, string>;

export function totalDoResumo(resumo: ResumoDePedidos): number {
  return resumo.Pendente + resumo.Processando + resumo.Finalizado;
}

// O status só anda para a frente: um aviso que chega depois de uma consulta mais nova não volta o
// pedido para trás.
function avanca(atual: StatusDoPedido, novo: StatusDoPedido): boolean {
  return STATUS_DO_PEDIDO.indexOf(novo) > STATUS_DO_PEDIDO.indexOf(atual);
}

/** O pedido com o status do aviso, quando o aviso é dele e anda para a frente. */
export function comMudanca<T extends Pedido>(pedido: T, mudanca: MudancaDeStatus): T {
  return pedido.id === mudanca.pedidoId && avanca(pedido.status, mudanca.statusNovo)
    ? { ...pedido, status: mudanca.statusNovo }
    : pedido;
}

/**
 * O detalhe com o aviso aplicado: o status muda e a transição entra no histórico, uma vez só (o
 * histórico já pode ter vindo com ela, se a consulta foi depois da mudança).
 */
export function detalheComMudanca(
  pedido: PedidoDetalhado,
  mudanca: MudancaDeStatus,
): PedidoDetalhado {
  if (pedido.id !== mudanca.pedidoId) {
    return pedido;
  }
  const status = avanca(pedido.status, mudanca.statusNovo) ? mudanca.statusNovo : pedido.status;
  const jaTem = pedido.historico.some((alteracao) => alteracao.statusNovo === mudanca.statusNovo);
  return {
    ...pedido,
    status,
    historico: jaTem
      ? pedido.historico
      : [
          ...pedido.historico,
          {
            statusAnterior: mudanca.statusAnterior,
            statusNovo: mudanca.statusNovo,
            ocorridoEm: mudanca.ocorridoEm,
          },
        ],
  };
}
