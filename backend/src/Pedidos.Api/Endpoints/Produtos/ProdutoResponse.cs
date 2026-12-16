using Pedidos.Application.Catalogo;

namespace Pedidos.Api.Endpoints.Produtos;

public sealed record ProdutoResponse(Guid Id, string Nome, decimal Preco, DateTimeOffset CriadoEm)
{
    // O preço sai com duas casas porque é assim que o Dinheiro o guarda.
    public static ProdutoResponse De(ProdutoCadastrado produto) =>
        new(produto.Id.Valor, produto.Nome.Valor, produto.Preco.Valor, produto.CriadoEm);
}
