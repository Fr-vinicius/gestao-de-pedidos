using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Catalogo;
using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal sealed class ConsultaDeProdutos(PedidosDbContext contexto) : IConsultaDeProdutos
{
    public Task<Pagina<ProdutoCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        OrdemDeProdutos ordem,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        // O nome é um objeto de valor: a conversão para texto é o que deixa o banco comparar e ordenar
        // por lower(nome), a expressão do índice (conta_id, lower(nome)).
        var produtos = contexto.Produtos.AsNoTracking();

        if (filtro.NomeExato is { } nome)
        {
            produtos = produtos.Where(produto => ((string)(object)produto.Nome).ToLower() == nome);
        }

        if (filtro.Trecho is { } trecho)
        {
            produtos = produtos.Where(produto => ((string)(object)produto.Nome).ToLower().Contains(trecho));
        }

        return Ordenar(produtos, ordem)
            .Select(produto => new ProdutoCadastrado(produto.Id, produto.Nome, produto.Preco, produto.CriadoEm))
            .PaginarAsync(paginacao, cancellationToken);
    }

    public Task<ProdutoCadastrado?> ObterAsync(ProdutoId id, CancellationToken cancellationToken) =>
        contexto.Produtos.AsNoTracking()
            .Where(produto => produto.Id == id)
            .Select(produto => new ProdutoCadastrado(produto.Id, produto.Nome, produto.Preco, produto.CriadoEm))
            .FirstOrDefaultAsync(cancellationToken);

    // O id desempata na mesma direção: é um UUID v7, que segue a ordem de cadastro, e sem ele dois
    // produtos com o mesmo preço poderiam trocar de página entre uma consulta e outra.
    private static IQueryable<Produto> Ordenar(IQueryable<Produto> produtos, OrdemDeProdutos ordem)
    {
        var ordenados = ordem.Campo switch
        {
            CampoDeOrdemDeProdutos.Preco => Por(produtos, produto => produto.Preco, ordem.Decrescente),
            CampoDeOrdemDeProdutos.CriadoEm => Por(produtos, produto => produto.CriadoEm, ordem.Decrescente),
            _ => Por(produtos, produto => ((string)(object)produto.Nome).ToLower(), ordem.Decrescente),
        };

        return ordem.Decrescente ? ordenados.ThenByDescending(produto => produto.Id) : ordenados.ThenBy(produto => produto.Id);
    }

    private static IOrderedQueryable<Produto> Por<TChave>(
        IQueryable<Produto> produtos,
        Expression<Func<Produto, TChave>> chave,
        bool decrescente) =>
        decrescente ? produtos.OrderByDescending(chave) : produtos.OrderBy(chave);
}
