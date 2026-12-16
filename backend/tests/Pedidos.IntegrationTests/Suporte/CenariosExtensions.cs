using Pedidos.Domain.Comum;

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
}
