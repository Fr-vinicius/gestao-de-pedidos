using System.Text;
using Argon;
using Pedidos.IntegrationTests.Suporte;

namespace Pedidos.GoldenTests.Formato;

/// <summary>
/// Respostas e mensagens no formato do arquivo aprovado: o status, os headers que fazem parte do
/// contrato e o corpo como chegou, campo a campo e na mesma ordem.
/// </summary>
internal static class GravacaoExtensions
{
    // Os headers que o contrato define. Os do servidor (Date, Server, Transfer-Encoding) ficam de fora.
    private static readonly string[] HeadersDoContrato =
    [
        "Location", "Cache-Control", "X-Total-Count", "X-Pagina", "X-Tamanho", "Idempotent-Replayed",
        "Retry-After", "X-Accel-Buffering", "Set-Cookie",
    ];

    public static async Task<object> GravarAsync(this HttpResponseMessage resposta)
    {
        // Os valores como vieram, sem passar pelo parser do HttpClient, que reordena o Cache-Control.
        var headers = new Dictionary<string, string>();
        if (resposta.Content.Headers.NonValidated.TryGetValues("Content-Type", out var tipo))
        {
            headers["Content-Type"] = tipo.ToString();
        }

        foreach (var nome in HeadersDoContrato)
        {
            if (resposta.Headers.NonValidated.TryGetValues(nome, out var valores))
            {
                headers[nome] = valores.ToString();
            }
        }

        var corpo = await resposta.Content.ReadAsStringAsync();

        return new
        {
            status = (int)resposta.StatusCode,
            headers,
            corpo = corpo.Length == 0 ? null : Json(corpo),
        };
    }

    public static object Gravar(this MensagemOuvida mensagem) => new
    {
        routing_key = mensagem.RoutingKey,
        message_id = mensagem.MessageId,
        correlation_id = mensagem.CorrelationId,
        type = mensagem.Type,
        content_type = mensagem.ContentType,
        persistente = mensagem.Persistente,
        headers = mensagem.Cabecalhos.ToDictionary(
            cabecalho => cabecalho.Key,
            cabecalho => cabecalho.Value is byte[] texto ? Encoding.UTF8.GetString(texto) : cabecalho.Value),
        corpo = Json(mensagem.Corpo),
    };

    // O número fica como veio ("249.90", e não 249.9): o contrato promete duas casas.
    private static JToken Json(string texto)
    {
        using var leitor = new JsonTextReader(new StringReader(texto)) { FloatParseHandling = FloatParseHandling.Decimal };
        return JToken.ReadFrom(leitor);
    }
}
