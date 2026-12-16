using System.Net;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

/// <summary>
/// Obrigatório 11, pela API: com um pool de uma conexão só, as requisições das duas contas passam, uma
/// depois da outra, pela mesma conexão física, e a conta que uma deixou na sessão do banco não vale
/// para a seguinte.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ConexaoReaproveitadaTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Pedidos = ApiDePedidosExtensions.Pedidos;

    [Fact]
    public async Task Requisicoes_de_contas_diferentes_na_mesma_conexao_do_pool_nao_se_enxergam()
    {
        var nomeDoPool = $"pool-de-uma-conexao-{Guid.NewGuid():N}";
        var umaConexaoSo = new NpgsqlConnectionStringBuilder(banco.ConexaoDaAplicacao)
        {
            MaxPoolSize = 1,
            ApplicationName = nomeDoPool,
        }.ConnectionString;
        await using var api = fabrica.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:App", umaConexaoSo));
        using var cliente = api.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CriarPedidoEmTextoAsync(contaA, "Cliente da A", "Produto da A");
        var daContaB = await cliente.CriarPedidoEmTextoAsync(contaB, "Cliente da B", "Produto da B");

        using var listaDeA = await cliente.ObterAsync(Pedidos, contaA.AccessToken);
        using var listaDeB = await cliente.ObterAsync(Pedidos, contaB.AccessToken);
        using var pedidoDeBLidoPorA = await cliente.ObterAsync($"{Pedidos}/{daContaB.Id()}", contaA.AccessToken);
        using var pedidoDeALidoPorB = await cliente.ObterAsync($"{Pedidos}/{daContaA.Id()}", contaB.AccessToken);

        (await listaDeA.LerJsonAsync()).Ids().ShouldBe([daContaA.Id()]);
        (await listaDeB.LerJsonAsync()).Ids().ShouldBe([daContaB.Id()]);
        await pedidoDeBLidoPorA.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Pedido não encontrado.", "pedido.nao_encontrado");
        await pedidoDeALidoPorB.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Pedido não encontrado.", "pedido.nao_encontrado");

        // Prova de que foi a mesma conexão: o banco viu um processo só com o nome deste pool.
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        (await conexao.UmAsync<long>("select count(*) from pg_stat_activity where application_name = @nome", ("nome", nomeDoPool)))
            .ShouldBe(1);
    }
}
