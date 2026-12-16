using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes;

/// <summary>Leitura direta, sem passar pelo agregado: a lista e o detalhe só são exibidos.</summary>
public interface IConsultaDeClientes
{
    /// <summary>Os clientes da conta, por nome sem diferenciar maiúsculas e, em empate, por id.</summary>
    Task<Pagina<ClienteCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken);

    Task<ClienteCadastrado?> ObterAsync(ClienteId id, CancellationToken cancellationToken);
}
