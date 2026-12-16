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

    /// <summary>
    /// Põe em fila quem procura um produto pelo mesmo nome, na mesma conta, para usar ou cadastrar. Sem
    /// isto, dois pedidos simultâneos com o mesmo nome novo cadastrariam o produto duas vezes. Chamar
    /// antes de <see cref="ListarPorNomeAsync"/>.
    /// </summary>
    Task TravarNomeAsync(ContaId conta, NomeDoProduto nome, CancellationToken cancellationToken);

    /// <summary>
    /// Os produtos da conta com este nome, comparado como <see cref="TextoDeNome.ParaComparar"/> compara.
    /// É um retrato para decidir: quem for usar um deles trava e lê de novo por <see cref="ObterPorIdAsync"/>.
    /// </summary>
    Task<IReadOnlyList<Produto>> ListarPorNomeAsync(NomeDoProduto nome, CancellationToken cancellationToken);

    Task<Produto?> ObterPorIdAsync(ProdutoId id, CancellationToken cancellationToken);

    Task<bool> TemPedidosAsync(ProdutoId id, CancellationToken cancellationToken);

    void Adicionar(Produto produto);

    void Remover(Produto produto);
}
