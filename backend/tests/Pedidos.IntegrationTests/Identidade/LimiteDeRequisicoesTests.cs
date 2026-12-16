using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

/// <summary>Cada teste sobe a API com os próprios limites: o contador é do servidor, e não pode vir de outro teste.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class LimiteDeRequisicoesTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string MuitasRequisicoes = "Muitas requisições. Aguardar antes de tentar novamente.";

    private WebApplicationFactory<Program> ComLimites(int login = 1000, int cadastro = 1000, int geral = 10000) =>
        fabrica.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("LimitesDeRequisicao:LoginPorMinuto", login.ToString());
            builder.UseSetting("LimitesDeRequisicao:CadastroPorMinuto", cadastro.ToString());
            builder.UseSetting("LimitesDeRequisicao:GeralPorMinuto", geral.ToString());
        });

    private static async Task DeveSerLimiteEstouradoAsync(HttpResponseMessage resposta)
    {
        await resposta.DeveSerProblemaAsync(HttpStatusCode.TooManyRequests, MuitasRequisicoes);

        var espera = resposta.Headers.RetryAfter.ShouldNotBeNull().Delta.ShouldNotBeNull();
        espera.ShouldBeInRange(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(60));
    }

    private static async Task<HttpResponseMessage> EntrarDoIpAsync(HttpClient cliente, string ip)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/auth/login");
        requisicao.Headers.Add("X-Forwarded-For", ip);
        requisicao.Content = JsonContent.Create(new { email = "ninguem@exemplo.com", senha = ApiDeIdentidadeExtensions.Senha });

        return await cliente.SendAsync(requisicao);
    }

    [Fact]
    public async Task Login_acima_do_limite_devolve_429_com_retry_after()
    {
        await using var limitada = ComLimites(login: 2);
        using var cliente = limitada.CreateClient();
        var email = ApiDeIdentidadeExtensions.NovoEmail();

        using var primeira = await cliente.EntrarAsync(email);
        using var segunda = await cliente.EntrarAsync(email);
        using var terceira = await cliente.EntrarAsync(email);

        primeira.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        segunda.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await DeveSerLimiteEstouradoAsync(terceira);

        // O limite do login não fecha as outras rotas.
        using var cadastro = await cliente.RegistrarAsync(email);
        cadastro.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Limite_do_login_e_contado_pelo_ip_que_o_proxy_repassa()
    {
        // Como no compose: a API atrás do Nginx, confiando no X-Forwarded-For dele.
        await using var atrasDoProxy = ComLimites(login: 1)
            .WithWebHostBuilder(builder => builder.UseSetting("ForwardedHeaders_Enabled", "true"));
        using var cliente = atrasDoProxy.CreateClient();

        using var primeiraDeUmIp = await EntrarDoIpAsync(cliente, "203.0.113.10");
        using var segundaDoMesmoIp = await EntrarDoIpAsync(cliente, "203.0.113.10");
        using var primeiraDeOutroIp = await EntrarDoIpAsync(cliente, "203.0.113.20");

        primeiraDeUmIp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await DeveSerLimiteEstouradoAsync(segundaDoMesmoIp);
        primeiraDeOutroIp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cadastro_acima_do_limite_devolve_429_com_retry_after()
    {
        await using var limitada = ComLimites(cadastro: 1);
        using var cliente = limitada.CreateClient();

        using var primeiro = await cliente.RegistrarAsync(ApiDeIdentidadeExtensions.NovoEmail());
        using var segundo = await cliente.RegistrarAsync(ApiDeIdentidadeExtensions.NovoEmail());

        primeiro.StatusCode.ShouldBe(HttpStatusCode.Created);
        await DeveSerLimiteEstouradoAsync(segundo);
    }

    [Fact]
    public async Task Limite_geral_e_contado_por_usuario()
    {
        await using var limitada = ComLimites(geral: 3);
        using var cliente = limitada.CreateClient();
        var maria = await cliente.AbrirSessaoAsync();
        var joao = await cliente.AbrirSessaoAsync();

        for (var requisicao = 1; requisicao <= 3; requisicao++)
        {
            using var dentroDoLimite = await cliente.ObterAsync("/auth/me", maria.AccessToken);
            dentroDoLimite.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var quartaDaMaria = await cliente.ObterAsync("/auth/me", maria.AccessToken);
        using var primeiraDoJoao = await cliente.ObterAsync("/auth/me", joao.AccessToken);

        await DeveSerLimiteEstouradoAsync(quartaDaMaria);
        primeiraDoJoao.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Limite_geral_sem_sessao_e_contado_por_ip_e_alcanca_o_refresh()
    {
        await using var limitada = ComLimites(geral: 2);
        using var cliente = limitada.CreateClient();

        using var primeira = await cliente.RenovarAsync(refreshToken: null);
        using var segunda = await cliente.RenovarAsync(refreshToken: null);
        using var terceira = await cliente.RenovarAsync(refreshToken: null);

        primeira.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        segunda.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        await DeveSerLimiteEstouradoAsync(terceira);
    }

    [Fact]
    public async Task Health_check_fica_fora_do_limite()
    {
        await using var limitada = ComLimites(geral: 1);
        using var cliente = limitada.CreateClient();

        for (var consulta = 1; consulta <= 5; consulta++)
        {
            using var vida = await cliente.GetAsync("/health/live");
            using var prontidao = await cliente.GetAsync("/health/ready");

            vida.StatusCode.ShouldBe(HttpStatusCode.OK);
            prontidao.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
    }
}
