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

    /// <summary>
    /// Põe em fila quem procura um cliente pelo mesmo nome, na mesma conta, para usar ou cadastrar. Sem
    /// isto, dois pedidos simultâneos com o mesmo nome novo cadastrariam o cliente duas vezes. Chamar
    /// antes de <see cref="ListarPorNomeAsync"/>.
    /// </summary>
    Task TravarNomeAsync(ContaId conta, NomeDoCliente nome, CancellationToken cancellationToken);

    /// <summary>
    /// Os clientes da conta com este nome, comparado como <see cref="TextoDeNome.ParaComparar"/> compara.
    /// É um retrato para decidir: quem for usar um deles trava e lê de novo por <see cref="ObterPorIdAsync"/>.
    /// </summary>
    Task<IReadOnlyList<Cliente>> ListarPorNomeAsync(NomeDoCliente nome, CancellationToken cancellationToken);

    Task<Cliente?> ObterPorIdAsync(ClienteId id, CancellationToken cancellationToken);

    Task<bool> TemPedidosAsync(ClienteId id, CancellationToken cancellationToken);

    void Adicionar(Cliente cliente);

    void Remover(Cliente cliente);
}
