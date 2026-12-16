using Pedidos.Application.Clientes;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Clientes.Suporte;

/// <summary>Guarda os clientes de todas as contas e, como o banco, só mostra os da conta da sessão.</summary>
internal sealed class ClientesEmMemoria(SessaoFalsa sessao) : IClienteRepository
{
    public List<Cliente> Itens { get; } = [];

    public HashSet<ClienteId> ComPedidos { get; } = [];

    /// <summary>Os clientes travados, na ordem. Em memória não há concorrência: quem prova a fila é a integração.</summary>
    public List<ClienteId> Travados { get; } = [];

    public IEnumerable<Cliente> DaContaDaSessao => Itens.Where(cliente => cliente.ContaId == sessao.ContaId);

    public Task TravarAsync(ClienteId id, CancellationToken cancellationToken)
    {
        Travados.Add(id);
        return Task.CompletedTask;
    }

    public Task<Cliente?> ObterPorIdAsync(ClienteId id, CancellationToken cancellationToken) =>
        Task.FromResult(DaContaDaSessao.SingleOrDefault(cliente => cliente.Id == id));

    public Task<bool> TemPedidosAsync(ClienteId id, CancellationToken cancellationToken) =>
        Task.FromResult(ComPedidos.Contains(id));

    public void Adicionar(Cliente cliente) => Itens.Add(cliente);

    public void Remover(Cliente cliente) => Itens.Remove(cliente);
}
