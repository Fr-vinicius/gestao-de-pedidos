using Pedidos.Application.Pedidos;

namespace Pedidos.Api.Endpoints.Pedidos;

// Os seis atributos do enunciado (id, cliente, produto, valor, status e data_criacao), com cliente e
// produto em texto: o nome no momento da venda. cliente_id e produto_id são campos a mais.
public sealed record PedidoResponse(
    Guid Id,
    string Cliente,
    string Produto,
    Guid ClienteId,
    Guid ProdutoId,
    decimal Valor,
    string Status,
    DateTimeOffset DataCriacao)
{
    // O valor sai com duas casas porque é assim que o Dinheiro o guarda, e o status, com a grafia do enunciado.
    public static PedidoResponse De(PedidoRegistrado pedido) =>
        new(
            pedido.Id.Valor,
            pedido.Cliente.Valor,
            pedido.Produto.Valor,
            pedido.ClienteId.Valor,
            pedido.ProdutoId.Valor,
            pedido.Valor.Valor,
            pedido.Status.ToString(),
            pedido.DataCriacao);
}
