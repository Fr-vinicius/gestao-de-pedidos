using Pedidos.Domain.Catalogo;

namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// Um dos produtos com o nome pedido, quando há mais de um. Vai na resposta do erro como está, para
/// quem chamou escolher o id.
/// </summary>
public sealed record ProdutoCandidato(Guid Id, string Nome, decimal Preco, DateTimeOffset CriadoEm)
{
    public static ProdutoCandidato De(Produto produto) =>
        new(produto.Id.Valor, produto.Nome.Valor, produto.Preco.Valor, produto.CriadoEm);
}
