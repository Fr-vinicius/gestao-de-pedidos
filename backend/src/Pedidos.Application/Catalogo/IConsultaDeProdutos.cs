using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo;

/// <summary>Leitura direta, sem passar pelo agregado: a lista e o detalhe só são exibidos.</summary>
public interface IConsultaDeProdutos
{
    /// <summary>
    /// Os produtos da conta, na ordem pedida e, em empate, por id na mesma direção. O nome ordena sem
    /// diferenciar maiúsculas.
    /// </summary>
    Task<Pagina<ProdutoCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        OrdemDeProdutos ordem,
        Paginacao paginacao,
        CancellationToken cancellationToken);

    Task<ProdutoCadastrado?> ObterAsync(ProdutoId id, CancellationToken cancellationToken);
}
