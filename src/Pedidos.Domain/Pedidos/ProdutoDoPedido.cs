using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Pedidos;

/// <summary>
/// O produto como estava no momento da venda, com o preço de cadastro daquele dia. O valor cobrado
/// no pedido pode ser outro.
/// </summary>
public sealed record ProdutoDoPedido(ProdutoId Id, NomeDoProduto Nome, Dinheiro PrecoDeCadastro);
