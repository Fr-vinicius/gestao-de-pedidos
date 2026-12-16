using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using EmailDoDominio = Pedidos.Domain.Comum.Email;

namespace Pedidos.Domain.Tests.Suporte;

/// <summary>Valores válidos prontos, para cada teste escrever só o que importa para ele.</summary>
internal static class Dados
{
    public static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public static readonly ContaId Conta = new(Guid.Parse("0193f6a0-1d2e-7f40-8a11-5b6c7d8e9f01"));

    public static Dinheiro Reais(decimal valor) => Dinheiro.Criar(valor).Valor;

    public static NomeDoCliente Cliente(string nome = "Maria Souza") => NomeDoCliente.Criar(nome).Valor;

    public static NomeDoProduto Produto(string nome = "Curso de Excel") => NomeDoProduto.Criar(nome).Valor;

    public static EmailDoDominio Email(string endereco = "maria@exemplo.com") => EmailDoDominio.Criar(endereco).Valor;

    public static Pedido PedidoPendente(DateTimeOffset? criadoEm = null) =>
        Pedido.Criar(
            new PedidoId(Guid.Parse("0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90")),
            Conta,
            new ClienteDoPedido(new ClienteId(Guid.Parse("0193f6a3-0000-7000-8000-000000000001")), Cliente()),
            new ProdutoDoPedido(new ProdutoId(Guid.Parse("0193f6a4-0000-7000-8000-000000000001")), Produto(), Reais(249.90m)),
            Reais(199.90m),
            criadoEm ?? Agora);
}
