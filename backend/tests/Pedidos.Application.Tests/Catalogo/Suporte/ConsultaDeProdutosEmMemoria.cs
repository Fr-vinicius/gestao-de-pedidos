using Pedidos.Application.Catalogo;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Catalogo.Suporte;

internal sealed class ConsultaDeProdutosEmMemoria(ProdutosEmMemoria produtos) : IConsultaDeProdutos
{
    public Task<Pagina<ProdutoCadastrado>> ListarAsync(
        FiltroPorNome filtro,
        Paginacao paginacao,
        CancellationToken cancellationToken)
    {
        var encontrados = produtos.DaContaDaSessao
            .Where(produto => filtro.NomeExato is null || EmMinusculas(produto.Nome) == filtro.NomeExato)
            .Where(produto => filtro.Trecho is null || EmMinusculas(produto.Nome).Contains(filtro.Trecho))
            .OrderBy(produto => EmMinusculas(produto.Nome), StringComparer.Ordinal)
            .ThenBy(produto => produto.Id.Valor)
            .Select(ProdutoCadastrado.De)
            .ToList();

        var itens = encontrados.Skip(paginacao.Pular).Take(paginacao.Tamanho).ToList();

        return Task.FromResult(new Pagina<ProdutoCadastrado>(itens, encontrados.Count, paginacao));
    }

    public Task<ProdutoCadastrado?> ObterAsync(ProdutoId id, CancellationToken cancellationToken) =>
        Task.FromResult(produtos.DaContaDaSessao.Where(produto => produto.Id == id).Select(ProdutoCadastrado.De).SingleOrDefault());

    private static string EmMinusculas(NomeDoProduto nome) => nome.Valor.ToLowerInvariant();
}
