using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Clientes;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class ClienteRepository(PedidosDbContext contexto, TravaPorChave trava) : IClienteRepository
{
    public Task TravarAsync(ClienteId id, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"clientes:cliente:{id.Valor:N}", cancellationToken);

    public Task TravarNomeAsync(ContaId conta, NomeDoCliente nome, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"clientes:nome:{conta.Valor:N}:{TextoDeNome.ParaComparar(nome.Valor)}", cancellationToken);

    public async Task<IReadOnlyList<Cliente>> ListarPorNomeAsync(NomeDoCliente nome, CancellationToken cancellationToken)
    {
        var procurado = TextoDeNome.ParaComparar(nome.Valor);

        // Sem rastrear: é um retrato para decidir, e quem for usar o cliente o lê de novo, já com a trava.
        // O nome já é guardado com um espaço só entre as palavras: basta comparar em minúsculas, que é a
        // expressão do índice (conta_id, lower(nome)).
        return await contexto.Clientes.AsNoTracking()
            .Where(cliente => ((string)(object)cliente.Nome).ToLower() == procurado)
            .OrderBy(cliente => cliente.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Cliente?> ObterPorIdAsync(ClienteId id, CancellationToken cancellationToken) =>
        contexto.Clientes.FirstOrDefaultAsync(cliente => cliente.Id == id, cancellationToken);

    public Task<bool> TemPedidosAsync(ClienteId id, CancellationToken cancellationToken) =>
        contexto.Pedidos.AnyAsync(pedido => pedido.Cliente.Id == id, cancellationToken);

    public void Adicionar(Cliente cliente) => contexto.Clientes.Add(cliente);

    public void Remover(Cliente cliente) => contexto.Clientes.Remove(cliente);
}
