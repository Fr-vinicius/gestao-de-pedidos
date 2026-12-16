using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Catalogo;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class ProdutoRepository(PedidosDbContext contexto, TravaPorChave trava) : IProdutoRepository
{
    public Task TravarAsync(ProdutoId id, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"catalogo:produto:{id.Valor:N}", cancellationToken);

    public Task TravarNomeAsync(ContaId conta, NomeDoProduto nome, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"catalogo:nome:{conta.Valor:N}:{TextoDeNome.ParaComparar(nome.Valor)}", cancellationToken);

    public async Task<IReadOnlyList<Produto>> ListarPorNomeAsync(NomeDoProduto nome, CancellationToken cancellationToken)
    {
        var procurado = TextoDeNome.ParaComparar(nome.Valor);

        // Sem rastrear: é um retrato para decidir, e quem for usar o produto o lê de novo, já com a trava.
        // O nome já é guardado com um espaço só entre as palavras: basta comparar em minúsculas, que é a
        // expressão do índice (conta_id, lower(nome)).
        return await contexto.Produtos.AsNoTracking()
            .Where(produto => ((string)(object)produto.Nome).ToLower() == procurado)
            .OrderBy(produto => produto.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Produto?> ObterPorIdAsync(ProdutoId id, CancellationToken cancellationToken) =>
        contexto.Produtos.FirstOrDefaultAsync(produto => produto.Id == id, cancellationToken);

    public Task<bool> TemPedidosAsync(ProdutoId id, CancellationToken cancellationToken) =>
        contexto.Pedidos.AnyAsync(pedido => pedido.Produto.Id == id, cancellationToken);

    public void Adicionar(Produto produto) => contexto.Produtos.Add(produto);

    public void Remover(Produto produto) => contexto.Produtos.Remove(produto);
}
