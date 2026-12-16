using Pedidos.Application.Pedidos;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class PedidoRepository(PedidosDbContext contexto) : IPedidoRepository
{
    public void Adicionar(Pedido pedido) => contexto.Pedidos.Add(pedido);
}
