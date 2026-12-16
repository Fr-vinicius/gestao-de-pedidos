using System.Text;
using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;
using static Pedidos.IntegrationTests.Suporte.ApiDeCadastrosExtensions;

namespace Pedidos.GoldenTests.Api;

/// <summary>
/// As respostas que o próprio framework gera, e não um endpoint: também em ProblemDetails, com o título
/// em português e o trace_id.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class RespostasDoFrameworkGoldenTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Rota_inexistente_id_que_nao_e_uuid_e_corpo_ilegivel()
    {
        await using var api = fabrica.ComRelogio(RelogioDaApi.NovoRelogio());
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var rotaComSessao = await cliente.ObterAsync("/rota-que-nao-existe", sessao.AccessToken);
        using var rotaSemSessao = await cliente.ObterAsync("/rota-que-nao-existe", accessToken: null);
        using var idQueNaoEUuid = await cliente.ObterAsync("/orders/123", sessao.AccessToken);
        using var corpoIlegivel = await cliente.EnviarAsync(
            HttpMethod.Post,
            "/orders",
            sessao.AccessToken,
            new StringContent("{\"valor\":", Encoding.UTF8, "application/json"),
            NovaChave());

        await Verify(new
        {
            rota_que_nao_existe_com_sessao = await rotaComSessao.GravarAsync(),
            rota_que_nao_existe_sem_sessao = await rotaSemSessao.GravarAsync(),
            id_que_nao_e_uuid = await idQueNaoEUuid.GravarAsync(),
            corpo_que_nao_e_json = await corpoIlegivel.GravarAsync(),
        });
    }
}
