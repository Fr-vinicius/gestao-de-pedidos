using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Clientes;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class ClienteRepository(PedidosDbContext contexto, TravaPorChave trava) : IClienteRepository
{
    public Task TravarAsync(ClienteId id, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"clientes:cliente:{id.Valor:N}", cancellationToken);

    public Task<Cliente?> ObterPorIdAsync(ClienteId id, CancellationToken cancellationToken) =>
        contexto.Clientes.FirstOrDefaultAsync(cliente => cliente.Id == id, cancellationToken);

    public Task<bool> TemPedidosAsync(ClienteId id, CancellationToken cancellationToken) =>
        contexto.Pedidos.AnyAsync(pedido => pedido.Cliente.Id == id, cancellationToken);

    public void Adicionar(Cliente cliente) => contexto.Clientes.Add(cliente);

    public void Remover(Cliente cliente) => contexto.Clientes.Remove(cliente);
}
