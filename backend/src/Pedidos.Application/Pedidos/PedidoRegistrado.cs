using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos;

/// <summary>
/// O pedido como os casos de uso o devolvem, na escrita e na leitura. O nome do cliente e o do produto
/// são os do momento da venda, guardados no próprio pedido.
/// </summary>
public sealed record PedidoRegistrado(
    PedidoId Id,
    ClienteId ClienteId,
    NomeDoCliente Cliente,
    ProdutoId ProdutoId,
    NomeDoProduto Produto,
    Dinheiro Valor,
    StatusDoPedido Status,
    DateTimeOffset DataCriacao)
{
    public static PedidoRegistrado De(Pedido pedido) =>
        new(
            pedido.Id,
            pedido.Cliente.Id,
            pedido.Cliente.Nome,
            pedido.Produto.Id,
            pedido.Produto.Nome,
            pedido.Valor,
            pedido.Status,
            pedido.DataCriacao);
}
