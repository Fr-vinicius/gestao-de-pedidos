using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo;

public interface IProdutoRepository
{
    /// <summary>
    /// Põe em fila quem altera, exclui ou usa o mesmo produto. O seguinte só passa quando a unidade de
    /// trabalho de quem chegou antes termina, e então já lê o que foi gravado. Chamar antes de ler.
    /// </summary>
    Task TravarAsync(ProdutoId id, CancellationToken cancellationToken);

    Task<Produto?> ObterPorIdAsync(ProdutoId id, CancellationToken cancellationToken);

    Task<bool> TemPedidosAsync(ProdutoId id, CancellationToken cancellationToken);

    void Adicionar(Produto produto);

    void Remover(Produto produto);
}
