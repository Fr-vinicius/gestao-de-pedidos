using Pedidos.Application.Pedidos;

namespace Pedidos.Api.Endpoints.Pedidos;

// O mesmo pedido da lista, mais o histórico de status em ordem.
public sealed record PedidoDetalhadoResponse(
    Guid Id,
    string Cliente,
    string Produto,
    Guid ClienteId,
    Guid ProdutoId,
    decimal Valor,
    string Status,
    DateTimeOffset DataCriacao,
    IReadOnlyList<AlteracaoDeStatusResponse> Historico)
{
    public static PedidoDetalhadoResponse De(PedidoComHistorico detalhe)
    {
        var pedido = PedidoResponse.De(detalhe.Pedido);

        return new(
            pedido.Id,
            pedido.Cliente,
            pedido.Produto,
            pedido.ClienteId,
            pedido.ProdutoId,
            pedido.Valor,
            pedido.Status,
            pedido.DataCriacao,
            [.. detalhe.Historico.Select(AlteracaoDeStatusResponse.De)]);
    }
}
