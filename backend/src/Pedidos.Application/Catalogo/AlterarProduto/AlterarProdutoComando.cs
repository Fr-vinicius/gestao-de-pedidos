using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.AlterarProduto;

public sealed record AlterarProdutoComando(ProdutoId Id, string? Nome, decimal? Preco);
