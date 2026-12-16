using Pedidos.Application.Clientes;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Clientes.Suporte;

/// <summary>Guarda os clientes de todas as contas e, como o banco, só mostra os da conta da sessão.</summary>
internal sealed class ClientesEmMemoria(SessaoFalsa sessao, List<string>? travas = null) : IClienteRepository
{
    public List<Cliente> Itens { get; } = [];

    public HashSet<ClienteId> ComPedidos { get; } = [];

    /// <summary>Os clientes travados, na ordem. Em memória não há concorrência: quem prova a fila é a integração.</summary>
    public List<ClienteId> Travados { get; } = [];

    /// <summary>Toda trava pedida, na ordem, numa lista que pode ser dividida com outro repositório.</summary>
    public List<string> Travas { get; } = travas ?? [];

    /// <summary>O que acontece enquanto alguém espera a trava de um cliente: é onde outra requisição o exclui.</summary>
    public Action<ClienteId>? EnquantoEsperaATrava { get; set; }

    public IEnumerable<Cliente> DaContaDaSessao => Itens.Where(cliente => cliente.ContaId == sessao.ContaId);

    public Task TravarAsync(ClienteId id, CancellationToken cancellationToken)
    {
        Travados.Add(id);
        Travas.Add($"cliente:{id}");
        EnquantoEsperaATrava?.Invoke(id);
        return Task.CompletedTask;
    }

    public Task TravarNomeAsync(ContaId conta, NomeDoCliente nome, CancellationToken cancellationToken)
    {
        Travas.Add($"nome de cliente:{TextoDeNome.ParaComparar(nome.Valor)}");
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Cliente>> ListarPorNomeAsync(NomeDoCliente nome, CancellationToken cancellationToken)
    {
        var procurado = TextoDeNome.ParaComparar(nome.Valor);

        return Task.FromResult<IReadOnlyList<Cliente>>(
            [.. DaContaDaSessao.Where(cliente => TextoDeNome.ParaComparar(cliente.Nome.Valor) == procurado).OrderBy(cliente => cliente.Id.Valor)]);
    }

    public Task<Cliente?> ObterPorIdAsync(ClienteId id, CancellationToken cancellationToken) =>
        Task.FromResult(DaContaDaSessao.SingleOrDefault(cliente => cliente.Id == id));

    public Task<bool> TemPedidosAsync(ClienteId id, CancellationToken cancellationToken) =>
        Task.FromResult(ComPedidos.Contains(id));

    public void Adicionar(Cliente cliente) => Itens.Add(cliente);

    public void Remover(Cliente cliente) => Itens.Remove(cliente);
}
