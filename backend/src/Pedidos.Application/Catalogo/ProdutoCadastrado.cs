using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo;

/// <summary>O cadastro de um produto como os casos de uso o devolvem, na escrita e na leitura.</summary>
public sealed record ProdutoCadastrado(ProdutoId Id, NomeDoProduto Nome, Dinheiro Preco, DateTimeOffset CriadoEm)
{
    public static ProdutoCadastrado De(Produto produto) =>
        new(produto.Id, produto.Nome, produto.Preco, produto.CriadoEm);
}
