import { type MudancaDeStatus, numeroDoPedido, TOM_DO_STATUS } from './pedido';

/** O texto do aviso de mudança de status: "Pedido #A1B2C3 · Processando" e cliente e produto. */
export function avisoDaMudanca(mudanca: MudancaDeStatus) {
  return {
    titulo: `Pedido ${numeroDoPedido(mudanca.pedidoId)} · ${mudanca.statusNovo}`,
    descricao: `${mudanca.cliente} · ${mudanca.produto}`,
    ponto: TOM_DO_STATUS[mudanca.statusNovo],
  };
}
