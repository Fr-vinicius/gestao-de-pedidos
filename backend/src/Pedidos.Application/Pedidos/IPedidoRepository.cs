using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos;

public interface IPedidoRepository
{
    void Adicionar(Pedido pedido);

    /// <summary>O pedido da conta da sessão, com o histórico, pronto para mudar de status. Nulo se não existe nela.</summary>
    Task<Pedido?> ObterPorIdAsync(PedidoId id, CancellationToken cancellationToken);
}
