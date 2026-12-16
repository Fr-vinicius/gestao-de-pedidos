using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Produtos;

public sealed record CadastrarProdutoRequest(
    [property: NomeValido] string? Nome,
    [property: DinheiroValido] decimal? Preco);
