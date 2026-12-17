using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes;

/// <summary>Leitura direta, sem passar pelo agregado: a lista e o detalhe só são exibidos.</summary>
public interface IConsultaDeClientes
{
    /// <summary>
    /// Os clientes da conta, na ordem pedida e, em empate, por id na mesma direção. Texto ordena sem
    /// diferenciar maiúsculas, e cliente sem e-mail fica no fim nas duas direções.
    /// </summary>
    Task<Pagina<ClienteCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        OrdemDeClientes ordem,
        Paginacao paginacao,
        CancellationToken cancellationToken);

    Task<ClienteCadastrado?> ObterAsync(ClienteId id, CancellationToken cancellationToken);
}
