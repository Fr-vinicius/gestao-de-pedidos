using System.Net;
using System.Text.Json;
using Shouldly;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>As rotas de /orders chamadas como um cliente de fora chama, sobre os mesmos auxiliares dos cadastros.</summary>
internal static class ApiDePedidosExtensions
{
    public const string Pedidos = "/orders";
    public const string Resumo = "/orders/summary";

    /// <summary>Cria pela API, com uma chave nova, e devolve o corpo da resposta 201.</summary>
    public static async Task<JsonElement> CriarPedidoAsync(this HttpClient cliente, SessaoAberta sessao, object corpo)
    {
        using var resposta = await cliente.CriarAsync(Pedidos, sessao.AccessToken, corpo, ApiDeCadastrosExtensions.NovaChave());
        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);

        return await resposta.LerJsonAsync();
    }

    /// <summary>Cria em texto, que é o jeito mais curto: o cliente e o produto são achados ou cadastrados pelo nome.</summary>
    public static Task<JsonElement> CriarPedidoEmTextoAsync(
        this HttpClient cliente,
        SessaoAberta sessao,
        string nomeDoCliente = "Maria Souza",
        string nomeDoProduto = "Curso de Excel",
        decimal valor = 249.90m) =>
        cliente.CriarPedidoAsync(sessao, new { cliente = nomeDoCliente, produto = nomeDoProduto, valor });

    public static Guid ClienteId(this JsonElement pedido) => pedido.GetProperty("cliente_id").GetGuid();

    public static Guid ProdutoId(this JsonElement pedido) => pedido.GetProperty("produto_id").GetGuid();

    public static Guid[] Ids(this JsonElement lista) => [.. lista.EnumerateArray().Select(item => item.Id())];
}
