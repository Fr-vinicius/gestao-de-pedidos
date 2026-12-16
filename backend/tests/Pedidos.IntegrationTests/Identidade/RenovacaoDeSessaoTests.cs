using System.Net;
using Microsoft.Net.Http.Headers;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class RenovacaoDeSessaoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string SessaoExpirada = "Sessão expirada. Entrar novamente para continuar.";
    private const string OrigemNaoPermitida = "Origem da requisição não permitida.";

    [Fact]
    public async Task Refresh_troca_o_refresh_token_e_devolve_outro_access_token()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.RenovarAsync(sessao.RefreshToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        resposta.Headers.CacheControl?.NoStore.ShouldBeTrue();

        var cookie = resposta.CookieDeRefreshToken();
        cookie.HttpOnly.ShouldBeTrue();
        cookie.Secure.ShouldBeTrue();
        cookie.SameSite.ShouldBe(SameSiteMode.Strict);
        cookie.Path.ToString().ShouldBe("/api/auth");

        var renovada = await resposta.LerSessaoAsync(sessao.Email);
        renovada.RefreshToken.ShouldNotBe(sessao.RefreshToken);
        renovada.AccessToken.ShouldNotBe(sessao.AccessToken);

        using var eu = await cliente.ObterAsync("/auth/me", renovada.AccessToken);
        eu.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var deNovo = await cliente.RenovarAsync(renovada.RefreshToken);
        deNovo.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // Teste obrigatório 13 de docs/ARQUITETURA.md.
    [Fact]
    public async Task Refresh_token_reutilizado_derruba_a_familia_inteira()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        using var primeira = await cliente.RenovarAsync(sessao.RefreshToken);
        var renovada = await primeira.LerSessaoAsync(sessao.Email);

        using var reuso = await cliente.RenovarAsync(sessao.RefreshToken);
        using var comOSucessor = await cliente.RenovarAsync(renovada.RefreshToken);

        await reuso.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SessaoExpirada, codigo: "refresh_token.inativo");
        await comOSucessor.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SessaoExpirada, codigo: "refresh_token.inativo");

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var revogados = await conexao.ListarAsync<bool>(
            """
            select t.revogado_em is not null from identidade.refresh_tokens t
            join identidade.usuarios u on u.id = t.usuario_id
            where u.email = @email
            """,
            ("email", sessao.Email));
        revogados.ShouldBe([true, true]);
    }

    [Fact]
    public async Task Reuso_nao_derruba_a_sessao_aberta_em_outro_login()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        using var login = await cliente.EntrarAsync(sessao.Email);
        var outraSessao = await login.LerSessaoAsync(sessao.Email);
        using var primeira = await cliente.RenovarAsync(sessao.RefreshToken);

        using var reuso = await cliente.RenovarAsync(sessao.RefreshToken);
        using var daOutraSessao = await cliente.RenovarAsync(outraSessao.RefreshToken);

        reuso.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        daOutraSessao.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("token-que-nunca-existiu")]
    public async Task Refresh_sem_cookie_valido_devolve_401_e_manda_apagar_o_cookie(string? refreshToken)
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.RenovarAsync(refreshToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SessaoExpirada, codigo: "refresh_token.inativo");
        var cookie = resposta.CookieDeRefreshToken();
        cookie.Value.ToString().ShouldBeEmpty();
        cookie.Expires.ShouldNotBeNull().ShouldBeLessThan(DateTimeOffset.UtcNow);
        cookie.Path.ToString().ShouldBe("/api/auth");
    }

    [Theory]
    [InlineData("https://outro-site.teste")]
    [InlineData("http://pedidos.teste")]
    [InlineData(null)]
    public async Task Refresh_de_origem_nao_permitida_e_recusado_sem_gastar_o_token(string? origem)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var recusada = await cliente.RenovarAsync(sessao.RefreshToken, origem);

        await recusada.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            OrigemNaoPermitida,
            codigo: "sessao.origem_nao_permitida");
        recusada.Headers.Contains(HeaderNames.SetCookie).ShouldBeFalse();

        // O token não chegou a ser usado: da origem certa, ele ainda renova.
        using var aceita = await cliente.RenovarAsync(sessao.RefreshToken);
        aceita.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_revoga_a_familia_e_apaga_o_cookie()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        using var renovacao = await cliente.RenovarAsync(sessao.RefreshToken);
        var renovada = await renovacao.LerSessaoAsync(sessao.Email);

        using var saida = await cliente.SairAsync(renovada.AccessToken, renovada.RefreshToken);

        saida.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookie = saida.CookieDeRefreshToken();
        cookie.Value.ToString().ShouldBeEmpty();
        cookie.Expires.ShouldNotBeNull().ShouldBeLessThan(DateTimeOffset.UtcNow);
        cookie.Path.ToString().ShouldBe("/api/auth");

        using var depois = await cliente.RenovarAsync(renovada.RefreshToken);
        await depois.DeveSerProblemaAsync(HttpStatusCode.Unauthorized, SessaoExpirada, codigo: "refresh_token.inativo");
    }

    [Fact]
    public async Task Logout_nao_derruba_a_sessao_de_outro_usuario()
    {
        using var cliente = fabrica.CreateClient();
        var maria = await cliente.AbrirSessaoAsync();
        var joao = await cliente.AbrirSessaoAsync();

        using var saida = await cliente.SairAsync(joao.AccessToken, maria.RefreshToken);
        using var daMaria = await cliente.RenovarAsync(maria.RefreshToken);

        saida.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        daMaria.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_sem_cookie_devolve_204()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var saida = await cliente.SairAsync(sessao.AccessToken, refreshToken: null);

        saida.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Logout_sem_token_devolve_401_e_nao_revoga_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var saida = await cliente.SairAsync(accessToken: null, sessao.RefreshToken);
        using var renovacao = await cliente.RenovarAsync(sessao.RefreshToken);

        await saida.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão ausente ou expirada. Entrar novamente para continuar.");
        renovacao.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
