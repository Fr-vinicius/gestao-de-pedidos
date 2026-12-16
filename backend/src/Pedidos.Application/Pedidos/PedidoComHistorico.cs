using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos;

/// <summary>O detalhe de um pedido: o pedido e as mudanças de status, na ordem em que aconteceram.</summary>
public sealed record PedidoComHistorico(PedidoRegistrado Pedido, IReadOnlyList<AlteracaoDeStatus> Historico)
{
    public static PedidoComHistorico De(Pedido pedido) => new(PedidoRegistrado.De(pedido), pedido.Historico);
}
