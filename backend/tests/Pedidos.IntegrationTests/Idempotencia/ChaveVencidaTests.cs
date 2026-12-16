using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Idempotencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ChaveVencidaTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Clientes = ApiDeCadastrosExtensions.Clientes;

    [Fact]
    public async Task Chave_vale_por_24_horas_e_depois_e_tratada_como_nova_e_sobrescrita()
    {
        // O relógio da API começa na hora de verdade, para o access token valer, e só anda quando o teste manda.
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var comRelogio = fabrica.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(servicos => servicos.AddSingleton<TimeProvider>(relogio)));
        using var cliente = comRelogio.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        var maria = new { nome = "Maria Souza" };
        var joao = new { nome = "João Lima" };

        using var primeira = await cliente.CriarAsync(Clientes, sessao.AccessToken, maria, chave);
        primeira.StatusCode.ShouldBe(HttpStatusCode.Created);

        relogio.Advance(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));
        using var aindaValendo = await cliente.CriarAsync(Clientes, sessao.AccessToken, maria, chave);
        aindaValendo.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");

        relogio.Advance(TimeSpan.FromSeconds(1));
        using var depoisDeVencer = await cliente.CriarAsync(Clientes, sessao.AccessToken, joao, chave);

        // Vencida, a chave não lembra do corpo antigo: não é 422, e o caso de uso roda de novo.
        depoisDeVencer.StatusCode.ShouldBe(HttpStatusCode.Created);
        depoisDeVencer.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();
        var novo = await depoisDeVencer.LerJsonAsync();
        novo.GetProperty("nome").GetString().ShouldBe("João Lima");

        // A linha antiga foi sobrescrita: a chave agora é da requisição nova, por mais 24 horas.
        using var repetida = await cliente.CriarAsync(Clientes, sessao.AccessToken, joao, chave);
        repetida.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");
        (await repetida.LerJsonAsync()).Id().ShouldBe(novo.Id());

        using var comOCorpoAntigo = await cliente.CriarAsync(Clientes, sessao.AccessToken, maria, chave);
        comOCorpoAntigo.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var linhas = await conexao.ListarAsync<DateTime>(
            "select expira_em from plataforma.chaves_idempotencia where conta_id = @conta and chave = @chave",
            ("conta", sessao.Conta().Valor),
            ("chave", Guid.Parse(chave)));
        linhas.ShouldHaveSingleItem().ShouldBe(relogio.GetUtcNow().UtcDateTime.AddHours(24), TimeSpan.FromSeconds(1));

        using var lista = await cliente.ObterAsync(Clientes, sessao.AccessToken);
        (await lista.LerJsonAsync()).Nomes().ShouldBe(["João Lima", "Maria Souza"]);
    }
}
