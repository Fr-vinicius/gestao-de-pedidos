using System.Net;
using System.Net.Http.Json;
using Microsoft.Net.Http.Headers;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class LoginTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string SenhaErrada = "senha-errada-1";
    private const string CredenciaisInvalidas =
        "E-mail ou senha incorretos. Após 5 tentativas erradas, o acesso fica bloqueado por 15 minutos.";

    [Fact]
    public async Task Login_devolve_200_com_o_access_token_no_corpo_e_o_refresh_token_em_cookie()
    {
        using var cliente = fabrica.CreateClient();
        var cadastro = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.EntrarAsync(cadastro.Email.ToUpperInvariant());

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        resposta.Headers.CacheControl?.NoStore.ShouldBeTrue();

        var cookie = resposta.CookieDeRefreshToken();
        cookie.HttpOnly.ShouldBeTrue();
        cookie.Secure.ShouldBeTrue();
        cookie.SameSite.ShouldBe(SameSiteMode.Strict);
        cookie.Path.ToString().ShouldBe("/api/auth");

        var sessao = await resposta.LerSessaoAsync(cadastro.Email);
        sessao.RefreshToken.ShouldNotBe(cadastro.RefreshToken);

        using var eu = await cliente.ObterAsync("/auth/me", sessao.AccessToken);
        eu.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Senha_errada_e_email_sem_cadastro_devolvem_o_mesmo_401()
    {
        using var cliente = fabrica.CreateClient();
        var cadastro = await cliente.AbrirSessaoAsync();

        using var comSenhaErrada = await cliente.EntrarAsync(cadastro.Email, SenhaErrada);
        using var semCadastro = await cliente.EntrarAsync(ApiDeIdentidadeExtensions.NovoEmail());

        var primeiro = await comSenhaErrada.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            CredenciaisInvalidas,
            codigo: "usuario.credenciais_invalidas");
        var segundo = await semCadastro.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            CredenciaisInvalidas,
            codigo: "usuario.credenciais_invalidas");

        // Fora o trace_id, as duas respostas são idênticas: nada diz qual dos dois e-mails existe.
        primeiro.EnumerateObject().Select(campo => campo.Name).ShouldBe(segundo.EnumerateObject().Select(campo => campo.Name));
        primeiro.GetProperty("type").GetString().ShouldBe(segundo.GetProperty("type").GetString());
        comSenhaErrada.Headers.Contains(HeaderNames.SetCookie).ShouldBeFalse();
        semCadastro.Headers.Contains(HeaderNames.SetCookie).ShouldBeFalse();
    }

    [Fact]
    public async Task Login_sem_email_valido_ou_sem_senha_devolve_400_com_os_erros_por_campo()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.PostAsJsonAsync("/auth/login", new { email = "sem-arroba" });

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.GetProperty("email")[0].GetString().ShouldBe("E-mail inválido. Use o formato nome@dominio.com.");
        erros.GetProperty("senha")[0].GetString().ShouldBe("Campo obrigatório.");
    }

    // Teste obrigatório 12 de docs/ARQUITETURA.md.
    [Fact]
    public async Task Login_bloqueia_depois_de_5_senhas_erradas()
    {
        using var cliente = fabrica.CreateClient();
        var cadastro = await cliente.AbrirSessaoAsync();

        for (var tentativa = 1; tentativa <= 4; tentativa++)
        {
            using var recusada = await cliente.EntrarAsync(cadastro.Email, SenhaErrada);
            await recusada.DeveSerProblemaAsync(
                HttpStatusCode.Unauthorized,
                CredenciaisInvalidas,
                codigo: "usuario.credenciais_invalidas");
        }

        using var quinta = await cliente.EntrarAsync(cadastro.Email, SenhaErrada);
        using var comASenhaCerta = await cliente.EntrarAsync(cadastro.Email);

        // O bloqueio responde igual à senha errada: só e-mail cadastrado bloqueia, e outro texto o denunciaria.
        await quinta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            CredenciaisInvalidas,
            codigo: "usuario.credenciais_invalidas");
        await comASenhaCerta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            CredenciaisInvalidas,
            codigo: "usuario.credenciais_invalidas");
        comASenhaCerta.Headers.Contains(HeaderNames.SetCookie).ShouldBeFalse();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var tentativas = await conexao.UmAsync<int>(
            "select tentativas_falhas from identidade.usuarios where email = @email and bloqueado_ate > now()",
            ("email", cadastro.Email));
        tentativas.ShouldBe(5);
    }

    [Fact]
    public async Task Bloqueio_de_um_usuario_nao_atinge_outro()
    {
        using var cliente = fabrica.CreateClient();
        var bloqueado = await cliente.AbrirSessaoAsync();
        var outro = await cliente.AbrirSessaoAsync();

        for (var tentativa = 1; tentativa <= 5; tentativa++)
        {
            using var recusada = await cliente.EntrarAsync(bloqueado.Email, SenhaErrada);
        }

        using var resposta = await cliente.EntrarAsync(outro.Email);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Log_do_login_nao_leva_senha_nem_token_e_mascara_o_email()
    {
        using var cliente = fabrica.CreateClient();
        var cadastro = await cliente.AbrirSessaoAsync();

        using var recusada = await cliente.EntrarAsync(cadastro.Email, SenhaErrada);
        using var aceita = await cliente.EntrarAsync(cadastro.Email);
        var sessao = await aceita.LerSessaoAsync(cadastro.Email);

        var dominio = cadastro.Email[cadastro.Email.IndexOf('@')..];
        var logs = string.Join(Environment.NewLine, fabrica.Logs.Linhas);
        logs.ShouldContain($"Login recusado para m***{dominio}: usuario.credenciais_invalidas.");
        logs.ShouldContain($"Conta registrada para m***{dominio}.");
        logs.ShouldNotContain(cadastro.Email);
        logs.ShouldNotContain(SenhaErrada);
        logs.ShouldNotContain(ApiDeIdentidadeExtensions.Senha);
        logs.ShouldNotContain(sessao.AccessToken);
        logs.ShouldNotContain(sessao.RefreshToken);
        logs.ShouldNotContain(cadastro.RefreshToken);
    }
}
