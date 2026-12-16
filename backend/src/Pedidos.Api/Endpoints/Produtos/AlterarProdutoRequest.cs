using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Produtos;

public sealed record AlterarProdutoRequest(
    [property: NomeValido] string? Nome,
    [property: DinheiroValido] decimal? Preco);
