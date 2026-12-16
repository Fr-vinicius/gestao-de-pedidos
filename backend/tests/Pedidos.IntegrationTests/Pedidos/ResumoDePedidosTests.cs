using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ResumoDePedidosTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Conta_sem_pedido_tem_os_tres_status_com_zero()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync(ApiDePedidosExtensions.Resumo, sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await resposta.Content.ReadAsStringAsync()).ShouldBe("""{"pendente":0,"processando":0,"finalizado":0}""");
    }

    // A rota não é capturada por /orders/{id}: "summary" não é um id.
    [Fact]
    public async Task Resumo_conta_os_pedidos_da_conta_em_cada_status()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var outraConta = await cliente.AbrirSessaoAsync();
        var pedidos = new List<Guid>();
        for (var i = 0; i < 4; i++)
        {
            pedidos.Add((await cliente.CriarPedidoEmTextoAsync(sessao)).Id());
        }

        await cliente.CriarPedidoEmTextoAsync(outraConta);
        await banco.AvancarPedidoAsync(sessao.Conta(), pedidos[0], finalizar: false);
        await banco.AvancarPedidoAsync(sessao.Conta(), pedidos[1], finalizar: true);

        using var resposta = await cliente.ObterAsync(ApiDePedidosExtensions.Resumo, sessao.AccessToken);

        var resumo = await resposta.LerJsonAsync();
        resumo.GetProperty("pendente").GetInt32().ShouldBe(2);
        resumo.GetProperty("processando").GetInt32().ShouldBe(1);
        resumo.GetProperty("finalizado").GetInt32().ShouldBe(1);
    }
}
