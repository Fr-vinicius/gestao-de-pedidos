using Pedidos.Application.Catalogo;
using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Comum;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Catalogo.Suporte;

internal sealed class ConsultaDeProdutosEmMemoria(ProdutosEmMemoria produtos) : IConsultaDeProdutos
{
    public Task<Pagina<ProdutoCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        OrdemDeProdutos ordem,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var filtrados = produtos.DaContaDaSessao
            .Where(produto => filtro.NomeExato is null || EmMinusculas(produto.Nome) == filtro.NomeExato)
            .Where(produto => filtro.Trecho is null || EmMinusculas(produto.Nome).Contains(filtro.Trecho));

        var encontrados = Ordenar(filtrados, ordem).Select(ProdutoCadastrado.De).ToList();

        var itens = encontrados.Skip(paginacao.Pular).Take(paginacao.Tamanho).ToList();

        return Task.FromResult(new Pagina<ProdutoCadastrado>(itens, encontrados.Count, paginacao));
    }

    public Task<ProdutoCadastrado?> ObterAsync(ProdutoId id, CancellationToken cancellationToken) =>
        Task.FromResult(produtos.DaContaDaSessao.Where(produto => produto.Id == id).Select(ProdutoCadastrado.De).SingleOrDefault());

    private static string EmMinusculas(NomeDoProduto nome) => nome.Valor.ToLowerInvariant();

    private static IEnumerable<Produto> Ordenar(IEnumerable<Produto> produtos, OrdemDeProdutos ordem)
    {
        Func<Produto, IComparable> chave = ordem.Campo switch
        {
            CampoDeOrdemDeProdutos.Preco => produto => produto.Preco.Valor,
            CampoDeOrdemDeProdutos.CriadoEm => produto => produto.CriadoEm,
            _ => produto => EmMinusculas(produto.Nome),
        };

        return ordem.Decrescente
            ? produtos.OrderByDescending(chave).ThenByDescending(produto => produto.Id.Valor)
            : produtos.OrderBy(chave).ThenBy(produto => produto.Id.Valor);
    }
}
