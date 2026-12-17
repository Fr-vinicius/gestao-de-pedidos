using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Catalogo;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class ProdutoRepository(PedidosDbContext contexto, TravaPorChave trava) : IProdutoRepository
{
    public Task TravarAsync(ProdutoId id, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"catalogo:produto:{id.Valor:N}", cancellationToken);

    public Task<Produto?> ObterPorIdAsync(ProdutoId id, CancellationToken cancellationToken) =>
        contexto.Produtos.FirstOrDefaultAsync(produto => produto.Id == id, cancellationToken);

    public Task<bool> TemPedidosAsync(ProdutoId id, CancellationToken cancellationToken) =>
        contexto.Pedidos.AnyAsync(pedido => pedido.Produto.Id == id, cancellationToken);

    public void Adicionar(Produto produto) => contexto.Produtos.Add(produto);

    public void Remover(Produto produto) => contexto.Produtos.Remove(produto);
}
