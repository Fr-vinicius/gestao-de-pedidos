using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos;

public interface IPedidoRepository
{
    void Adicionar(Pedido pedido);
}
