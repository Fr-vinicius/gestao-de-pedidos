using Microsoft.EntityFrameworkCore;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.IntegrationTests.Suporte;

internal static class CenariosExtensions
{
    /// <summary>Grava, pela aplicação e com a conta na sessão, o mínimo para existir um pedido.</summary>
    public static async Task<Venda> GravarVendaAsync(this BancoFixture banco, ContaId conta)
    {
        var cliente = Dados.Cliente(conta);
        var produto = Dados.Produto(conta);
        var pedido = Dados.Pedido(conta, cliente, produto);

        await using var sessao = banco.AbrirSessao(conta);
        sessao.Contexto.AddRange(cliente, produto, pedido);
        await sessao.Contexto.SaveChangesAsync();

        return new Venda(conta, cliente, produto, pedido);
    }

    /// <summary>Grava um pedido para um cliente e um produto que já existem na conta, como a criação de pedidos fará.</summary>
    public static async Task GravarPedidoAsync(this BancoFixture banco, ContaId conta, Guid clienteId, Guid produtoId)
    {
        await using var sessao = banco.AbrirSessao(conta);
        var cliente = await sessao.Contexto.Clientes.SingleAsync(c => c.Id == new ClienteId(clienteId));
        var produto = await sessao.Contexto.Produtos.SingleAsync(p => p.Id == new ProdutoId(produtoId));

        sessao.Contexto.Add(Dados.Pedido(conta, cliente, produto));
        await sessao.Contexto.SaveChangesAsync();
    }

    /// <summary>Leva o pedido a Processando e, se pedido, a Finalizado, pelo agregado, como o worker fará.</summary>
    public static async Task AvancarPedidoAsync(this BancoFixture banco, ContaId conta, Guid pedidoId, bool finalizar)
    {
        await using var sessao = banco.AbrirSessao(conta);
        var pedido = await sessao.Contexto.Pedidos.SingleAsync(p => p.Id == new PedidoId(pedidoId));

        pedido.IniciarProcessamento(DateTimeOffset.UtcNow).Sucesso.ShouldBeTrue();
        if (finalizar)
        {
            pedido.Finalizar(DateTimeOffset.UtcNow).Sucesso.ShouldBeTrue();
        }

        await sessao.Contexto.SaveChangesAsync();
    }
}
