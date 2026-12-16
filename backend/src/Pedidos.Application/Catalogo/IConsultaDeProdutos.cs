using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo;

/// <summary>Leitura direta, sem passar pelo agregado: a lista e o detalhe só são exibidos.</summary>
public interface IConsultaDeProdutos
{
    /// <summary>Os produtos da conta, por nome sem diferenciar maiúsculas e, em empate, por id.</summary>
    Task<Pagina<ProdutoCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken);

    Task<ProdutoCadastrado?> ObterAsync(ProdutoId id, CancellationToken cancellationToken);
}
