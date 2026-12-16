using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// As rotas de /customers e /products chamadas como um cliente de fora chama: JSON com os nomes do
/// contrato, token no header e, nos POSTs, a Idempotency-Key.
/// </summary>
internal static class ApiDeCadastrosExtensions
{
    public const string Clientes = "/customers";
    public const string Produtos = "/products";

    public const string HeaderDaChave = "Idempotency-Key";
    public const string HeaderDeRepeticao = "Idempotent-Replayed";

    public static string NovaChave() => Guid.NewGuid().ToString();

    /// <summary>POST com token e Idempotency-Key. Chave nula manda a requisição sem o header.</summary>
    public static Task<HttpResponseMessage> CriarAsync(
        this HttpClient cliente,
        string rota,
        string? accessToken,
        object corpo,
        string? chave) =>
        cliente.EnviarAsync(HttpMethod.Post, rota, accessToken, JsonContent.Create(corpo), chave);

    public static Task<HttpResponseMessage> AlterarAsync(this HttpClient cliente, string rota, string? accessToken, object corpo) =>
        cliente.EnviarAsync(HttpMethod.Put, rota, accessToken, JsonContent.Create(corpo));

    public static Task<HttpResponseMessage> ExcluirAsync(this HttpClient cliente, string rota, string? accessToken) =>
        cliente.EnviarAsync(HttpMethod.Delete, rota, accessToken);

    public static async Task<HttpResponseMessage> EnviarAsync(
        this HttpClient cliente,
        HttpMethod metodo,
        string rota,
        string? accessToken,
        HttpContent? corpo = null,
        string? chave = null)
    {
        using var requisicao = new HttpRequestMessage(metodo, rota) { Content = corpo };
        requisicao.ComToken(accessToken);
        if (chave is not null)
        {
            requisicao.Headers.Add(HeaderDaChave, chave);
        }

        return await cliente.SendAsync(requisicao);
    }

    /// <summary>Cadastra pela API, com uma chave nova, e devolve o corpo da resposta 201.</summary>
    public static Task<JsonElement> CadastrarClienteAsync(
        this HttpClient cliente,
        SessaoAberta sessao,
        string nome = "Maria Souza",
        string? email = null) =>
        cliente.CadastrarAsync(Clientes, sessao, new { nome, email });

    /// <summary>Cadastra pela API, com uma chave nova, e devolve o corpo da resposta 201.</summary>
    public static Task<JsonElement> CadastrarProdutoAsync(
        this HttpClient cliente,
        SessaoAberta sessao,
        string nome = "Curso de Excel",
        decimal preco = 249.90m) =>
        cliente.CadastrarAsync(Produtos, sessao, new { nome, preco });

    public static Guid Id(this JsonElement recurso) => recurso.GetProperty("id").GetGuid();

    public static string[] Nomes(this JsonElement lista) =>
        [.. lista.EnumerateArray().Select(item => item.GetProperty("nome").GetString().ShouldNotBeNull())];

    public static string Header(this HttpResponseMessage resposta, string nome) =>
        resposta.Headers.GetValues(nome).ShouldHaveSingleItem();

    /// <summary>A conta da sessão, lida do access token, para preparar e conferir dados direto no banco.</summary>
    public static ContaId Conta(this SessaoAberta sessao) =>
        new(Guid.Parse(new JsonWebToken(sessao.AccessToken).GetClaim("conta_id").Value));

    private static async Task<JsonElement> CadastrarAsync(this HttpClient cliente, string rota, SessaoAberta sessao, object corpo)
    {
        using var resposta = await cliente.CriarAsync(rota, sessao.AccessToken, corpo, NovaChave());
        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await resposta.LerJsonAsync();
    }
}
