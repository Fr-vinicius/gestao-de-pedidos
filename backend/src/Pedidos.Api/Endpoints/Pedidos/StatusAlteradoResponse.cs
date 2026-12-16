using Pedidos.Application.Pedidos.Integracao;

namespace Pedidos.Api.Endpoints.Pedidos;

// O evento "status" do stream: os mesmos campos da mensagem StatusDoPedidoAlterado, escritos no
// formato da API. A data sai em UTC com milissegundos, como no histórico do GET /orders/{id}.
public sealed record StatusAlteradoResponse(
    string EventType,
    Guid CorrelationId,
    int Versao,
    Guid PedidoId,
    Guid ContaId,
    string StatusAnterior,
    string StatusNovo,
    DateTimeOffset OcorridoEm,
    string ClienteNome,
    string ProdutoNome)
{
    public static StatusAlteradoResponse De(OrderStatusChanged aviso) =>
        new(
            aviso.EventType,
            aviso.CorrelationId,
            aviso.Versao,
            aviso.PedidoId,
            aviso.ContaId,
            aviso.StatusAnterior,
            aviso.StatusNovo,
            new DateTimeOffset(aviso.OcorridoEm),
            aviso.ClienteNome,
            aviso.ProdutoNome);
}
