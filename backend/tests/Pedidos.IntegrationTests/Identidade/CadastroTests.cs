using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Net.Http.Headers;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class CadastroTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Cadastro_devolve_201_com_o_access_token_no_corpo_e_o_refresh_token_em_cookie()
    {
        using var cliente = fabrica.CreateClient();
        var antes = DateTimeOffset.UtcNow;

        using var resposta = await cliente.RegistrarAsync(ApiDeIdentidadeExtensions.NovoEmail());

        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        resposta.Headers.CacheControl?.NoStore.ShouldBeTrue();

        var corpo = await resposta.LerJsonAsync();
        corpo.GetProperty("access_token").GetString().ShouldNotBeNullOrWhiteSpace();
        corpo.GetProperty("expira_em").GetDateTimeOffset().ShouldBe(antes.AddMinutes(15), TimeSpan.FromMinutes(1));
        corpo.GetProperty("expira_em").GetString().ShouldNotBeNull().ShouldEndWith("Z");

        var cookie = resposta.CookieDeRefreshToken();
        cookie.HttpOnly.ShouldBeTrue();
        cookie.Secure.ShouldBeTrue();
        cookie.SameSite.ShouldBe(SameSiteMode.Strict);
        cookie.Path.ToString().ShouldBe("/api/auth");
        cookie.Expires.ShouldNotBeNull().ShouldBe(antes.AddDays(7), TimeSpan.FromMinutes(1));

        // O refresh token vai só no cookie: o JavaScript da página nunca o vê.
        corpo.GetRawText().ShouldNotContain(cookie.Value.ToString());
    }

    [Fact]
    public async Task Cadastro_grava_a_senha_e_o_refresh_token_so_em_hash()
    {
        using var cliente = fabrica.CreateClient();
        var email = ApiDeIdentidadeExtensions.NovoEmail();

        using var resposta = await cliente.RegistrarAsync(email);
        var refreshToken = resposta.CookieDeRefreshToken().Value.ToString();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var senhaHash = await conexao.UmAsync<string>(
            "select senha_hash from identidade.usuarios where email = @email",
            ("email", email));
        var tokensGravados = await conexao.ListarAsync<string>(
            """
            select token_hash from identidade.refresh_tokens t
            join identidade.usuarios u on u.id = t.usuario_id
            where u.email = @email
            """,
            ("email", email));

        senhaHash.ShouldNotContain(ApiDeIdentidadeExtensions.Senha);
        tokensGravados.ShouldBe([Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)))]);
    }

    [Fact]
    public async Task Cadastro_invalido_devolve_400_com_os_erros_por_campo_nos_nomes_do_json()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.PostAsJsonAsync(
            "/auth/register",
            new { nome_da_conta = " ", nome = new string('a', 121), email = "sem-arroba", senha = "1234567" });

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(
            ["nome_da_conta", "nome", "email", "senha"],
            ignoreOrder: true);
        erros.GetProperty("nome_da_conta")[0].GetString().ShouldBe("Campo obrigatório.");
        erros.GetProperty("nome")[0].GetString().ShouldBe("Use no máximo 120 caracteres.");
        erros.GetProperty("email")[0].GetString().ShouldBe("E-mail inválido. Use o formato nome@dominio.com.");
        erros.GetProperty("senha")[0].GetString().ShouldBe("Senha deve ter de 8 a 128 caracteres.");
    }

    [Fact]
    public async Task Cadastro_sem_nenhum_campo_devolve_400_com_todos_os_campos()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.PostAsJsonAsync("/auth/register", new { });

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        problema.GetProperty("errors").EnumerateObject().Select(campo => campo.Name).ShouldBe(
            ["nome_da_conta", "nome", "email", "senha"],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Email_ja_cadastrado_devolve_409_e_nao_cria_outra_conta()
    {
        using var cliente = fabrica.CreateClient();
        var email = ApiDeIdentidadeExtensions.NovoEmail();
        using var primeira = await cliente.RegistrarAsync(email);

        using var segunda = await cliente.RegistrarAsync(email.ToUpperInvariant(), nomeDaConta: "Outra loja");

        await segunda.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "E-mail já cadastrado. Entrar com este e-mail ou usar outro.",
            codigo: "usuario.email_ja_cadastrado");
        segunda.Headers.Contains(HeaderNames.SetCookie).ShouldBeFalse();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var usuarios = await conexao.UmAsync<long>(
            "select count(*) from identidade.usuarios where email = @email",
            ("email", email));
        usuarios.ShouldBe(1);
    }

    [Fact]
    public async Task Corpo_que_nao_e_json_devolve_400_em_problem_details()
    {
        using var cliente = fabrica.CreateClient();
        using var corpo = new StringContent("{ isto não é json", Encoding.UTF8, "application/json");

        using var resposta = await cliente.PostAsync("/auth/register", corpo);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.BadRequest,
            "Requisição inválida. Conferir o formato do corpo enviado.");
    }
}
