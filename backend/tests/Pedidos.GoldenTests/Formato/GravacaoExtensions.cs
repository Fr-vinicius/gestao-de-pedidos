using System.Text;
using Argon;
using Pedidos.Application.Analises;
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
            corpo = corpo.Length == 0 ? null : SemTraceId(Json(corpo)),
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

    /// <summary>
    /// A conversa que o modelo falso recebeu: as instruções e as ferramentas da primeira chamada e, em cada
    /// volta, o prazo, os resultados que chegaram e o que o modelo devolveu.
    /// </summary>
    public static object Gravar(this ConversaDeRoteiro conversa) => new
    {
        sistema = conversa.Instrucoes.Sistema,
        contexto = conversa.Instrucoes.Contexto,
        ferramentas = conversa.Instrucoes.Ferramentas.Select(ferramenta => new
        {
            nome = ferramenta.Nome,
            descricao = ferramenta.Descricao,
            esquema = Json(ferramenta.Esquema.GetRawText()),
        }),
        pergunta = conversa.Instrucoes.Pergunta,
        voltas = conversa.Voltas.Select(volta => new
        {
            prazo_em_segundos = volta.Prazo.TotalSeconds,
            recebido = volta.Recebido.Select(resultado => new
            {
                id = resultado.Id,
                conteudo = Json(resultado.Conteudo),
                com_erro = resultado.ComErro,
            }),
            devolvido = volta.Devolvido.Falhou ? new { erro = volta.Devolvido.Erro.Codigo } : Gravar(volta.Devolvido.Valor),
        }),
    };

    private static object Gravar(VoltaDoModelo volta) => new
    {
        fim = volta.Fim.ToString(),
        texto = volta.Texto,
        ferramentas_pedidas = volta.PedidosDeFerramenta.Select(pedido => new
        {
            id = pedido.Id,
            nome = pedido.Nome,
            argumentos = Json(pedido.Argumentos.GetRawText()),
        }),
    };

    // O trace id do erro é aleatório e tem o formato de um Guid sem hífens: sem a troca, o Verify o
    // numeraria junto com os ids (Guid_1, Guid_2...).
    private static JToken SemTraceId(JToken corpo)
    {
        if (corpo is JObject problema && problema.ContainsKey("trace_id"))
        {
            problema["trace_id"] = "{trace_id}";
        }

        return corpo;
    }

    // O número fica como veio ("249.90", e não 249.9): o contrato promete duas casas.
    private static JToken Json(string texto)
    {
        using var leitor = new JsonTextReader(new StringReader(texto)) { FloatParseHandling = FloatParseHandling.Decimal };
        return JToken.ReadFrom(leitor);
    }
}
