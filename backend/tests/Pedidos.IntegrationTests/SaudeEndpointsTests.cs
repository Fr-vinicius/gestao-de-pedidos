using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests;

[Collection(ColecaoDeBanco.Nome)]
public sealed class SaudeEndpointsTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Vida_responde_200()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/health/live");

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
