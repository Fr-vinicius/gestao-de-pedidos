using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Net.Http.Headers;
using Shouldly;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// As rotas de /auth chamadas como um cliente de fora chama: JSON escrito com os nomes do contrato,
/// token no header e cookie montado à mão, já que o cliente de teste não fala HTTPS nem passa pelo /api.
/// </summary>
internal static class ApiDeIdentidadeExtensions
{
    public const string Senha = "senha-de-teste-1";
    public const string NomeDoCookie = "refresh_token";

    public static string NovoEmail() => $"maria.{Guid.NewGuid():N}@exemplo.com";

    public static Task<HttpResponseMessage> RegistrarAsync(
        this HttpClient cliente,
        string email,
        string senha = Senha,
        string nome = "Maria Souza",
        string nomeDaConta = "Loja da Maria") =>
        cliente.PostAsJsonAsync("/auth/register", new { nome_da_conta = nomeDaConta, nome, email, senha });

    public static Task<HttpResponseMessage> EntrarAsync(this HttpClient cliente, string email, string senha = Senha) =>
        cliente.PostAsJsonAsync("/auth/login", new { email, senha });

    /// <summary>Cadastra uma conta nova e devolve a sessão que o cadastro abre.</summary>
    public static async Task<SessaoAberta> AbrirSessaoAsync(
        this HttpClient cliente,
        string nome = "Maria Souza",
        string nomeDaConta = "Loja da Maria")
    {
        var email = NovoEmail();
        using var resposta = await cliente.RegistrarAsync(email, nome: nome, nomeDaConta: nomeDaConta);
        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await resposta.LerSessaoAsync(email);
    }

    public static async Task<SessaoAberta> LerSessaoAsync(this HttpResponseMessage resposta, string email)
    {
        var corpo = await resposta.LerJsonAsync();
        var accessToken = corpo.GetProperty("access_token").GetString().ShouldNotBeNull();

        return new SessaoAberta(email, accessToken, resposta.CookieDeRefreshToken().Value.ToString());
    }

    public static async Task<HttpResponseMessage> ObterAsync(this HttpClient cliente, string rota, string? accessToken)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, rota);
        requisicao.ComToken(accessToken);

        return await cliente.SendAsync(requisicao);
    }

    public static async Task<HttpResponseMessage> RenovarAsync(
        this HttpClient cliente,
        string? refreshToken,
        string? origem = ApiFactory.OrigemPermitida)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/auth/refresh");
        requisicao.ComCookie(refreshToken);
        if (origem is not null)
        {
            requisicao.Headers.Add(HeaderNames.Origin, origem);
        }

        return await cliente.SendAsync(requisicao);
    }

    public static async Task<HttpResponseMessage> SairAsync(this HttpClient cliente, string? accessToken, string? refreshToken)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
        requisicao.ComToken(accessToken);
        requisicao.ComCookie(refreshToken);

        return await cliente.SendAsync(requisicao);
    }

    public static async Task<JsonElement> LerJsonAsync(this HttpResponseMessage resposta)
    {
        await using var corpo = await resposta.Content.ReadAsStreamAsync();
        using var documento = await JsonDocument.ParseAsync(corpo);

        return documento.RootElement.Clone();
    }

    /// <summary>Confere que o erro veio em ProblemDetails, com o status no corpo e o trace_id, e devolve o corpo.</summary>
    public static async Task<JsonElement> DeveSerProblemaAsync(
        this HttpResponseMessage resposta,
        HttpStatusCode status,
        string titulo,
        string? codigo = null)
    {
        resposta.StatusCode.ShouldBe(status);
        resposta.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

        var problema = await resposta.LerJsonAsync();
        problema.GetProperty("status").GetInt32().ShouldBe((int)status);
        problema.GetProperty("title").GetString().ShouldBe(titulo);
        problema.GetProperty("trace_id").GetString().ShouldNotBeNull().ShouldMatch("^[0-9a-f]{32}$");
        problema.TryGetProperty("traceId", out _).ShouldBeFalse();

        if (codigo is null)
        {
            problema.TryGetProperty("codigo", out _).ShouldBeFalse();
        }
        else
        {
            problema.GetProperty("codigo").GetString().ShouldBe(codigo);
        }

        return problema;
    }

    public static SetCookieHeaderValue CookieDeRefreshToken(this HttpResponseMessage resposta)
    {
        resposta.Headers.TryGetValues(HeaderNames.SetCookie, out var cookies).ShouldBeTrue("a resposta não trouxe Set-Cookie.");

        return SetCookieHeaderValue.ParseList(cookies?.ToList())
            .Where(cookie => cookie.Name == NomeDoCookie)
            .ShouldHaveSingleItem();
    }

    public static void ComToken(this HttpRequestMessage requisicao, string? accessToken)
    {
        if (accessToken is not null)
        {
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }
    }

    private static void ComCookie(this HttpRequestMessage requisicao, string? refreshToken)
    {
        if (refreshToken is not null)
        {
            requisicao.Headers.Add(HeaderNames.Cookie, $"{NomeDoCookie}={refreshToken}");
        }
    }
}
