using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Catalogo;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal sealed class ConsultaDeProdutos(PedidosDbContext contexto) : IConsultaDeProdutos
{
    public Task<Pagina<ProdutoCadastrado>> ListarAsync(
        FiltroPorNome filtro,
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

        return produtos
            .OrderBy(produto => ((string)(object)produto.Nome).ToLower())
            .ThenBy(produto => produto.Id)
            .Select(produto => new ProdutoCadastrado(produto.Id, produto.Nome, produto.Preco, produto.CriadoEm))
            .PaginarAsync(paginacao, cancellationToken);
    }

    public Task<ProdutoCadastrado?> ObterAsync(ProdutoId id, CancellationToken cancellationToken) =>
        contexto.Produtos.AsNoTracking()
            .Where(produto => produto.Id == id)
            .Select(produto => new ProdutoCadastrado(produto.Id, produto.Nome, produto.Preco, produto.CriadoEm))
            .FirstOrDefaultAsync(cancellationToken);
}
