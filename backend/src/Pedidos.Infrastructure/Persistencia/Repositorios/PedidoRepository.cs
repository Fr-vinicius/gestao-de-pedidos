using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Pedidos;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class PedidoRepository(PedidosDbContext contexto) : IPedidoRepository
{
    public void Adicionar(Pedido pedido) => contexto.Pedidos.Add(pedido);

    // O histórico é parte do agregado e vem junto. O filtro da conta e o RLS escondem pedido de outra conta.
    public Task<Pedido?> ObterPorIdAsync(PedidoId id, CancellationToken cancellationToken) =>
        contexto.Pedidos.SingleOrDefaultAsync(pedido => pedido.Id == id, cancellationToken);
}
