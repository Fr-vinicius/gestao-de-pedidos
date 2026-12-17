using System.Net.Http.Json;
using static Pedidos.IntegrationTests.Suporte.PassoDoRoteiro;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>As rotas de perguntas chamadas como um cliente de fora chama, e o roteiro do modelo falso para as perguntas do enunciado.</summary>
internal static class ApiDePerguntasExtensions
{
    public const string Perguntas = "/analytics/ask";
    public const string StatusDoModulo = "/analytics/ask/status";

    public const string PedidosDeHoje = "Quantos pedidos temos hoje?";
    public const string TempoParaAprovar = "Qual o tempo médio para aprovar os pedidos?";
    public const string Pendentes = "Quantos pedidos estão pendentes?";
    public const string FinalizadosNoMes = "Qual o valor total de pedidos finalizados este mês?";

    public static Task<HttpResponseMessage> PerguntarAsync(this HttpClient cliente, string? accessToken, string? pergunta) =>
        cliente.EnviarAsync(HttpMethod.Post, Perguntas, accessToken, JsonContent.Create(new { pergunta }));

    /// <summary>
    /// O que o modelo faria com as quatro perguntas do enunciado: escolhe a ferramenta, recebe o resultado e
    /// repete o número formatado. Os números da resposta saem do banco, e não do roteiro.
    /// </summary>
    public static ModeloDeRoteiro ComAsPerguntasDoEnunciado(this ModeloDeRoteiro modelo) =>
        modelo
            .Quando(
                PedidosDeHoje,
                PedirFerramentas(("contar_pedidos", new { periodo = "hoje" }), ("somar_valor_pedidos", new { periodo = "hoje" })),
                Responder(resultados =>
                    $"Hoje foram criados {resultados[0].GetProperty("quantidade").GetInt32()} pedidos, somando {resultados[1].GetProperty("total_formatado").GetString()}."))
            .Quando(
                TempoParaAprovar,
                PedirFerramentas(("tempo_medio_aprovacao", new { periodo = "tudo" })),
                Responder(resultados =>
                    $"O tempo médio de aprovação é {resultados[0].GetProperty("media_formatada").GetString()}, em {resultados[0].GetProperty("quantidade").GetInt32()} pedidos finalizados."))
            .Quando(
                Pendentes,
                PedirFerramentas(("contar_pedidos", new { status = "Pendente", periodo = "tudo" })),
                Responder(resultados => $"Há {resultados[0].GetProperty("quantidade").GetInt32()} pedidos pendentes."))
            .Quando(
                FinalizadosNoMes,
                PedirFerramentas(("somar_valor_pedidos", new { status = "Finalizado", periodo = "este_mes" })),
                Responder(resultados => $"Os pedidos finalizados este mês somam {resultados[0].GetProperty("total_formatado").GetString()}."));
}
