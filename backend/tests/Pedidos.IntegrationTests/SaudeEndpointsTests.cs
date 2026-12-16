using System.Net;
using Microsoft.AspNetCore.Hosting;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests;

[Collection(ColecaoDeBanco.Nome)]
public sealed class SaudeEndpointsTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    // Porta onde ninguém escuta: a conexão é recusada na hora, como com o banco fora do ar.
    private const string BancoForaDoAr = "Host=127.0.0.1;Port=1;Database=pedidos;Username=pedidos_app;Password=fora;Timeout=2";

    [Fact]
    public async Task Vida_responde_200()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/health/live");

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Prontidao_responde_200_com_o_banco_no_ar()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/health/ready");

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Com_o_banco_fora_do_ar_a_prontidao_responde_503_e_a_vida_continua_200()
    {
        await using var semBanco = fabrica.WithWebHostBuilder(api => api.UseSetting("ConnectionStrings:App", BancoForaDoAr));
        using var cliente = semBanco.CreateClient();

        using var prontidao = await cliente.GetAsync("/health/ready");
        using var vida = await cliente.GetAsync("/health/live");

        prontidao.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        vida.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // Obrigatório 14: um broker só deste teste, derrubado com a API de pé.
    [Fact]
    public async Task Com_o_RabbitMQ_fora_do_ar_a_prontidao_responde_503_e_a_vida_continua_200()
    {
        await using var broker = BancoFixture.CriarBroker();
        await broker.StartAsync();
        await using var comBrokerProprio = fabrica.WithWebHostBuilder(api =>
        {
            foreach (var (chave, valor) in BancoFixture.ConfiguracaoDo(BancoFixture.BrokerDe(broker)))
            {
                api.UseSetting(chave, valor);
            }
        });
        using var cliente = comBrokerProprio.CreateClient();

        using (var noAr = await cliente.GetAsync("/health/ready"))
        {
            noAr.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await broker.StopAsync();

        await Esperar.AteAsync("a prontidão responder 503", async () =>
        {
            using var prontidao = await cliente.GetAsync("/health/ready");
            return prontidao.StatusCode == HttpStatusCode.ServiceUnavailable;
        });
        using var vida = await cliente.GetAsync("/health/live");
        vida.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
