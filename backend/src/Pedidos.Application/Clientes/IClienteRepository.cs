using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes;

public interface IClienteRepository
{
    /// <summary>
    /// Põe em fila quem altera, exclui ou usa o mesmo cliente. O seguinte só passa quando a unidade de
    /// trabalho de quem chegou antes termina, e então já lê o que foi gravado. Chamar antes de ler.
    /// </summary>
    Task TravarAsync(ClienteId id, CancellationToken cancellationToken);

    Task<Cliente?> ObterPorIdAsync(ClienteId id, CancellationToken cancellationToken);

    Task<bool> TemPedidosAsync(ClienteId id, CancellationToken cancellationToken);

    void Adicionar(Cliente cliente);

    void Remover(Cliente cliente);
}
