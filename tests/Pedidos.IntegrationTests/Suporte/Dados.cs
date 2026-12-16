using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Agregados válidos prontos, com ids novos a cada chamada: os testes dividem o mesmo banco.</summary>
internal static class Dados
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public static ContaId NovaConta() => new(Guid.CreateVersion7());

    public static Cliente Cliente(ContaId conta, string nome = "Maria Souza", string? email = null) =>
        Domain.Clientes.Cliente.Cadastrar(
            new ClienteId(Guid.CreateVersion7()),
            conta,
            NomeDoCliente.Criar(nome).Valor,
            email is null ? null : Email.Criar(email).Valor,
            Agora);

    public static Produto Produto(ContaId conta, string nome = "Curso de Excel", decimal preco = 249.90m) =>
        Domain.Catalogo.Produto.Cadastrar(
            new ProdutoId(Guid.CreateVersion7()),
            conta,
            NomeDoProduto.Criar(nome).Valor,
            Dinheiro.Criar(preco).Valor,
            Agora);

    public static Pedido Pedido(ContaId conta, Cliente cliente, Produto produto, decimal valor = 199.90m) =>
        Domain.Pedidos.Pedido.Criar(
            new PedidoId(Guid.CreateVersion7()),
            conta,
            new ClienteDoPedido(cliente.Id, cliente.Nome),
            new ProdutoDoPedido(produto.Id, produto.Nome, produto.Preco),
            Dinheiro.Criar(valor).Valor,
            Agora);
}
