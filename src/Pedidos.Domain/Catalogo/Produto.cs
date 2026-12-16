using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Catalogo;

/// <summary>O que é vendido, com nome e preço. Cadastrado por uma conta e visível só para ela.</summary>
public sealed class Produto : RaizDeAgregado<ProdutoId>
{
    private Produto(ProdutoId id, ContaId contaId, NomeDoProduto nome, Dinheiro preco, DateTimeOffset criadoEm)
        : base(id)
    {
        ContaId = contaId;
        Nome = nome;
        Preco = preco;
        CriadoEm = criadoEm;
    }

    public ContaId ContaId { get; }

    public NomeDoProduto Nome { get; private set; }

    public Dinheiro Preco { get; private set; }

    public DateTimeOffset CriadoEm { get; }

    public static Produto Cadastrar(
        ProdutoId id,
        ContaId contaId,
        NomeDoProduto nome,
        Dinheiro preco,
        DateTimeOffset agora) =>
        new(id, contaId, nome, preco, agora);

    /// <summary>Mudar o preço não muda os pedidos já feitos: cada pedido guarda o preço do dia da venda.</summary>
    public void Alterar(NomeDoProduto nome, Dinheiro preco)
    {
        Nome = nome;
        Preco = preco;
    }
}
