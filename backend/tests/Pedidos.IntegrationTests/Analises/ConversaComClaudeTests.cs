using System.Net;
using System.Text;
using System.Text.Json;
using Anthropic;
using Microsoft.Extensions.Logging.Abstractions;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.Ferramentas;
using Pedidos.Infrastructure.IA;
using Shouldly;

namespace Pedidos.IntegrationTests.Analises;

/// <summary>
/// O adaptador da Claude API com o SDK de verdade e o HTTP trocado por respostas gravadas no formato da
/// documentação: nada sai da máquina. Confere o pedido que o SDK monta (modelo, esforço, ferramentas
/// estritas, modelo de reserva) e a leitura de cada fim de volta, sem precisar da chave.
/// </summary>
public sealed class ConversaComClaudeTests
{
    private const string Modelo = "claude-opus-5-5";
    private const string Pergunta = "Quantos pedidos temos hoje?";
    private static readonly TimeSpan Prazo = TimeSpan.FromSeconds(20);

    private static readonly InstrucoesDaConversa Instrucoes = new(
        "Instruções fixas.",
        "Hoje é 17/12/2026 (quinta-feira), fuso America/Sao_Paulo.",
        [new DefinicaoDeFerramenta("contar_pedidos", "Conta os pedidos.", CamposDeArgumento.Esquema([CamposDeArgumento.Periodo], CamposDeArgumento.CamposDoPeriodo()))],
        Pergunta);

    private const string PedidoDeFerramentas = """
        {
          "id": "msg_01", "type": "message", "role": "assistant", "model": "claude-opus-5-5",
          "content": [
            { "type": "thinking", "thinking": "", "signature": "assinatura-do-raciocinio" },
            { "type": "tool_use", "id": "toolu_01", "name": "contar_pedidos", "input": { "periodo": "hoje" } },
            { "type": "tool_use", "id": "toolu_02", "name": "contar_pedidos", "input": { "periodo": "semana" } }
          ],
          "stop_reason": "tool_use", "stop_sequence": null,
          "usage": { "input_tokens": 1200, "output_tokens": 80 }
        }
        """;

    private const string RespostaFinal = """
        {
          "id": "msg_02", "type": "message", "role": "assistant", "model": "claude-opus-5-5",
          "content": [ { "type": "text", "text": "Hoje foram criados 12 pedidos." } ],
          "stop_reason": "end_turn", "stop_sequence": null,
          "usage": { "input_tokens": 1400, "output_tokens": 30 }
        }
        """;

    [Fact]
    public async Task Primeira_volta_pede_com_esforco_baixo_ferramentas_estritas_e_modelo_de_reserva()
    {
        var provedor = new ProvedorGravado((HttpStatusCode.OK, PedidoDeFerramentas));
        var conversa = NovaConversa(provedor);

        var volta = await conversa.EnviarAsync([], Prazo, CancellationToken.None);

        volta.Valor.Fim.ShouldBe(FimDaVolta.Ferramentas);
        volta.Valor.Uso.ShouldBe(new UsoDeTokens(1200, 80));
        volta.Valor.PedidosDeFerramenta.Select(pedido => (pedido.Id, pedido.Nome, pedido.Argumentos.GetRawText())).ShouldBe(
        [
            ("toolu_01", "contar_pedidos", """{"periodo":"hoje"}"""),
            ("toolu_02", "contar_pedidos", """{"periodo":"semana"}"""),
        ]);

        var requisicao = provedor.Requisicoes.ShouldHaveSingleItem();
        requisicao.Caminho.ShouldEndWith("/v1/messages");
        requisicao.Beta.ShouldContain("server-side-fallback-2026-07-01");
        var corpo = requisicao.Corpo;
        corpo.GetProperty("model").GetString().ShouldBe(Modelo);
        corpo.GetProperty("max_tokens").GetInt32().ShouldBe(4096);
        corpo.GetProperty("output_config").GetProperty("effort").GetString().ShouldBe("low");
        corpo.GetProperty("fallbacks").GetString().ShouldBe("default");
        corpo.TryGetProperty("tool_choice", out _).ShouldBeFalse();
        corpo.TryGetProperty("thinking", out _).ShouldBeFalse();
        // O prompt fixo e a data de hoje vão em blocos separados: o primeiro fica igual entre requisições.
        corpo.GetProperty("system").EnumerateArray().Select(bloco => (bloco.GetProperty("type").GetString(), bloco.GetProperty("text").GetString())).ShouldBe(
        [
            ("text", "Instruções fixas."),
            ("text", "Hoje é 17/12/2026 (quinta-feira), fuso America/Sao_Paulo."),
        ]);
        var ferramenta = corpo.GetProperty("tools").EnumerateArray().ShouldHaveSingleItem();
        ferramenta.GetProperty("name").GetString().ShouldBe("contar_pedidos");
        ferramenta.GetProperty("strict").GetBoolean().ShouldBeTrue();
        ferramenta.GetProperty("input_schema").GetProperty("additionalProperties").GetBoolean().ShouldBeFalse();
        var mensagem = corpo.GetProperty("messages").EnumerateArray().ShouldHaveSingleItem();
        mensagem.GetProperty("role").GetString().ShouldBe("user");
        Texto(mensagem.GetProperty("content")).ShouldBe(Pergunta);
    }

    // A configuração de cada modelo (docs/CLAUDE-API.md): o Opus 5.5 e o Haiku 5.5 com raciocínio
    // adaptativo, o Sonnet 5.5 desligado com between_tools, e o Haiku 5.5 sem modelo de reserva.
    [Theory]
    [InlineData("claude-opus-5-5", null, true)]
    [InlineData("claude-sonnet-5-5", "between_tools", true)]
    [InlineData("claude-haiku-5-5", null, false)]
    public async Task Cada_modelo_vai_com_o_proprio_raciocinio_e_so_os_que_aceitam_levam_a_reserva(string modelo, string? raciocinio, bool comReserva)
    {
        var provedor = new ProvedorGravado((HttpStatusCode.OK, RespostaFinal));

        await NovaConversa(provedor, modelo).EnviarAsync([], Prazo, CancellationToken.None);

        var requisicao = provedor.Requisicoes.ShouldHaveSingleItem();
        var corpo = requisicao.Corpo;
        corpo.GetProperty("model").GetString().ShouldBe(modelo);
        corpo.GetProperty("output_config").GetProperty("effort").GetString().ShouldBe("low");
        if (raciocinio is null)
        {
            corpo.TryGetProperty("thinking", out _).ShouldBeFalse();
        }
        else
        {
            corpo.GetProperty("thinking").GetRawText().ShouldBe($$"""{"type":"{{raciocinio}}"}""");
        }

        corpo.TryGetProperty("fallbacks", out _).ShouldBe(comReserva);
        requisicao.Beta.Contains("server-side-fallback-2026-07-01").ShouldBe(comReserva);
    }

    [Fact]
    public async Task Segunda_volta_devolve_a_resposta_anterior_inteira_e_todos_os_resultados_numa_mensagem_so()
    {
        var provedor = new ProvedorGravado((HttpStatusCode.OK, PedidoDeFerramentas), (HttpStatusCode.OK, RespostaFinal));
        var conversa = NovaConversa(provedor);
        await conversa.EnviarAsync([], Prazo, CancellationToken.None);

        var volta = await conversa.EnviarAsync(
            [
                new ResultadoDeFerramenta("toolu_01", """{"quantidade":12}""", ComErro: false),
                new ResultadoDeFerramenta("toolu_02", """{"erro":"Valor inválido em periodo."}""", ComErro: true),
            ],
            Prazo,
            CancellationToken.None);

        volta.Valor.Fim.ShouldBe(FimDaVolta.Resposta);
        volta.Valor.Texto.ShouldBe("Hoje foram criados 12 pedidos.");

        var mensagens = provedor.Requisicoes[1].Corpo.GetProperty("messages").EnumerateArray().ToList();
        mensagens.Count.ShouldBe(3);
        mensagens[1].GetProperty("role").GetString().ShouldBe("assistant");
        JsonElement.DeepEquals(
            mensagens[1].GetProperty("content"),
            JsonSerializer.Deserialize<JsonElement>(PedidoDeFerramentas).GetProperty("content")).ShouldBeTrue(
            "o conteúdo do modelo, com o bloco de raciocínio e a assinatura, volta sem alteração.");
        mensagens[2].GetProperty("role").GetString().ShouldBe("user");
        var resultados = mensagens[2].GetProperty("content").EnumerateArray();
        resultados.Select(bloco => (
            bloco.GetProperty("type").GetString(),
            bloco.GetProperty("tool_use_id").GetString(),
            Texto(bloco.GetProperty("content")),
            bloco.GetProperty("is_error").GetBoolean())).ShouldBe(
        [
            ("tool_result", "toolu_01", """{"quantidade":12}""", false),
            ("tool_result", "toolu_02", """{"erro":"Valor inválido em periodo."}""", true),
        ]);
    }

    [Theory]
    [InlineData("""{ "type": "text", "text": "Sem resposta." }""", "refusal", FimDaVolta.Recusa)]
    [InlineData("""{ "type": "tool_use", "id": "toolu_01", "name": "contar_pedidos", "input": { "periodo": "ho" } }""", "max_tokens", FimDaVolta.Cortada)]
    [InlineData("""{ "type": "text", "text": "Hoje foram" }""", "model_context_window_exceeded", FimDaVolta.Cortada)]
    [InlineData("""{ "type": "text", "text": "Hoje foram criados 12 pedidos." }""", "end_turn", FimDaVolta.Resposta)]
    public async Task O_fim_da_volta_sai_do_stop_reason_antes_do_conteudo(string bloco, string fim, FimDaVolta esperado)
    {
        var provedor = new ProvedorGravado((HttpStatusCode.OK, Mensagem(bloco, fim)));

        var volta = await NovaConversa(provedor).EnviarAsync([], Prazo, CancellationToken.None);

        volta.Valor.Fim.ShouldBe(esperado);
    }

    [Fact]
    public async Task Fim_que_nao_se_espera_sem_ferramenta_do_servidor_e_falha_do_provedor()
    {
        var provedor = new ProvedorGravado((HttpStatusCode.OK, Mensagem("""{ "type": "text", "text": "" }""", "pause_turn")));

        var volta = await NovaConversa(provedor).EnviarAsync([], Prazo, CancellationToken.None);

        volta.Erro.ShouldBe(ErrosDePerguntas.ProvedorIndisponivel);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "api_error")]
    [InlineData(HttpStatusCode.TooManyRequests, "rate_limit_error")]
    [InlineData(HttpStatusCode.Unauthorized, "authentication_error")]
    public async Task Erro_do_provedor_vira_provedor_indisponivel(HttpStatusCode status, string tipo)
    {
        var provedor = new ProvedorGravado((status, $$"""{ "type": "error", "error": { "type": "{{tipo}}", "message": "Falha de teste." } }"""));

        var volta = await NovaConversa(provedor).EnviarAsync([], Prazo, CancellationToken.None);

        volta.Erro.ShouldBe(ErrosDePerguntas.ProvedorIndisponivel);
    }

    [Fact]
    public async Task Provedor_que_nao_responde_no_prazo_vira_tempo_esgotado()
    {
        var provedor = new ProvedorGravado();

        var volta = await NovaConversa(provedor).EnviarAsync([], TimeSpan.FromMilliseconds(200), CancellationToken.None);

        volta.Erro.ShouldBe(ErrosDePerguntas.TempoEsgotado);
    }

    private static ConversaComClaude NovaConversa(ProvedorGravado provedor, string modelo = Modelo) =>
        new(
            new AnthropicClient { ApiKey = "chave-falsa-de-teste", HttpClient = new HttpClient(provedor), MaxRetries = 0 },
            modelo,
            Instrucoes,
            NullLogger.Instance);

    private static string Mensagem(string bloco, string fim) => $$"""
        {
          "id": "msg_03", "type": "message", "role": "assistant", "model": "claude-opus-5-5",
          "content": [ {{bloco}} ],
          "stop_reason": "{{fim}}", "stop_sequence": null,
          "usage": { "input_tokens": 10, "output_tokens": 5 }
        }
        """;

    // O SDK pode escrever um texto como string ou como lista de blocos de texto: os dois dizem o mesmo.
    private static string? Texto(JsonElement conteudo) => conteudo.ValueKind == JsonValueKind.Array
        ? string.Concat(conteudo.EnumerateArray().Select(bloco => bloco.GetProperty("text").GetString()))
        : conteudo.GetString();

    private sealed record RequisicaoGravada(string Caminho, string Beta, JsonElement Corpo);

    /// <summary>Responde com o que foi gravado, na ordem. Sem resposta gravada, fica parado até o prazo cancelar.</summary>
    private sealed class ProvedorGravado(params (HttpStatusCode Status, string Corpo)[] respostas) : HttpMessageHandler
    {
        private int _proxima;

        public List<RequisicaoGravada> Requisicoes { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var corpo = request.Content is null ? "{}" : await request.Content.ReadAsStringAsync(cancellationToken);
            var beta = request.Headers.TryGetValues("anthropic-beta", out var valores) ? string.Join(',', valores) : string.Empty;
            Requisicoes.Add(new RequisicaoGravada(request.RequestUri?.AbsolutePath ?? string.Empty, beta, JsonSerializer.Deserialize<JsonElement>(corpo)));

            if (_proxima >= respostas.Length)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            var (status, texto) = respostas[_proxima++];
            return new HttpResponseMessage(status) { Content = new StringContent(texto, Encoding.UTF8, "application/json") };
        }
    }
}
