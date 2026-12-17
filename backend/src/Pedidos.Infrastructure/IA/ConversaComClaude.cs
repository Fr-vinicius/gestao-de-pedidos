using System.Diagnostics;
using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Logging;
using Pedidos.Application.Analises;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.IA;

/// <summary>
/// Uma pergunta na Claude API, volta a volta. O que o modelo responde volta inteiro e sem alteração na
/// volta seguinte, inclusive os blocos de raciocínio, que o provedor recusa se mexidos. Falha do provedor
/// e prazo esgotado viram erro de módulo indisponível aqui, e o caso de uso nunca vê o SDK.
/// </summary>
public sealed class ConversaComClaude : IConversaComModelo
{
    // O teto cobre o raciocínio e a resposta curta: passar dele é resposta cortada, e não chamada maior.
    private const int MaximoDeTokens = 4096;

    // Na recusa por política, o próprio provedor tenta o modelo de reserva que indica para a categoria.
    private const string BetaDoModeloDeReserva = "server-side-fallback-2026-07-01";

    private readonly AnthropicClient _cliente;
    private readonly string _modelo;
    private readonly PerfilDoModelo _perfil;
    private readonly ILogger _logger;
    private readonly List<BetaTextBlockParam> _sistema;
    private readonly List<BetaToolUnion> _ferramentas;
    private readonly List<BetaMessageParam> _mensagens;

    public ConversaComClaude(AnthropicClient cliente, string modelo, InstrucoesDaConversa instrucoes, ILogger logger)
    {
        _cliente = cliente;
        _modelo = modelo;
        _perfil = PerfilDoModelo.De(modelo);
        _logger = logger;
        _sistema = [new() { Text = instrucoes.Sistema }, new() { Text = instrucoes.Contexto }];
        _ferramentas = [.. instrucoes.Ferramentas.Select(Ferramenta)];
        _mensagens = [new BetaUserMessageParam { Content = instrucoes.Pergunta }];
    }

    public async Task<Resultado<VoltaDoModelo>> EnviarAsync(
        IReadOnlyList<ResultadoDeFerramenta> resultados,
        TimeSpan prazo,
        CancellationToken cancellationToken)
    {
        if (resultados.Count > 0)
        {
            _mensagens.Add(new BetaUserMessageParam { Content = resultados.Select(BlocoDeResultado).ToList() });
        }

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limite.CancelAfter(prazo);
        var inicio = Stopwatch.GetTimestamp();

        BetaMessage resposta;
        try
        {
            resposta = await _cliente.Beta.Messages.Create(Parametros(), limite.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.ProvedorSemResposta(_modelo, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
            return ErrosDePerguntas.TempoEsgotado;
        }
        catch (AnthropicApiException excecao)
        {
            _logger.ProvedorRecusouChamada(excecao, _modelo, (int)excecao.StatusCode);
            return ErrosDePerguntas.ProvedorIndisponivel;
        }
        catch (AnthropicException excecao)
        {
            _logger.ProvedorFalhou(excecao, _modelo);
            return ErrosDePerguntas.ProvedorIndisponivel;
        }

        _mensagens.Add(new BetaAssistantMessageParam { Content = resposta.Content.Select(bloco => new BetaContentBlockParam(bloco.Json)).ToList() });

        var fimDoProvedor = resposta.StopReason?.Raw() ?? "nenhum";
        _logger.ChamadaConcluida(
            _modelo,
            fimDoProvedor,
            resposta.Usage.InputTokens,
            resposta.Usage.OutputTokens,
            Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);

        return Converter(resposta);
    }

    // Sem perfil com reserva, nem o parâmetro nem o beta vão: o Haiku 5.5 não tem modelo de reserva.
    private MessageCreateParams Parametros()
    {
        var parametros = new MessageCreateParams
        {
            Model = _modelo,
            MaxTokens = MaximoDeTokens,
            System = _sistema,
            Messages = _mensagens,
            Tools = _ferramentas,
            OutputConfig = new BetaOutputConfig { Effort = PerfilDoModelo.Esforco },
            Thinking = _perfil.Thinking,
        };

        return _perfil.ComReserva
            ? parametros with { Betas = [BetaDoModeloDeReserva], Fallbacks = new Default() }
            : parametros;
    }

    // Confere sempre por que o modelo parou antes de ler o conteúdo: a recusa chega com HTTP 200, e um
    // pedido de ferramenta cortado no limite pode parecer um JSON válido.
    private static Resultado<VoltaDoModelo> Converter(BetaMessage resposta)
    {
        var texto = string.Concat(resposta.Content.Select(bloco => bloco.TryPickText(out var trecho) ? trecho.Text : string.Empty));
        var pedidos = resposta.Content
            .Select(bloco => bloco.TryPickToolUse(out var uso) ? new PedidoDeFerramenta(uso.ID, uso.Name, JsonSerializer.SerializeToElement(uso.Input)) : null)
            .OfType<PedidoDeFerramenta>()
            .ToList();
        var consumo = new UsoDeTokens(resposta.Usage.InputTokens, resposta.Usage.OutputTokens);

        FimDaVolta? fim = resposta.StopReason?.Value() switch
        {
            BetaStopReason.ToolUse when pedidos.Count > 0 => FimDaVolta.Ferramentas,
            BetaStopReason.EndTurn or BetaStopReason.StopSequence or BetaStopReason.ToolUse => FimDaVolta.Resposta,
            BetaStopReason.Refusal => FimDaVolta.Recusa,
            BetaStopReason.MaxTokens or BetaStopReason.ModelContextWindowExceeded => FimDaVolta.Cortada,
            _ => null,
        };

        // Sem ferramenta do servidor na chamada, nenhum outro fim é esperado: é tratado como falha do provedor.
        return fim is { } conhecido
            ? Resultado.Ok(new VoltaDoModelo(conhecido, texto, pedidos, consumo))
            : ErrosDePerguntas.ProvedorIndisponivel;
    }

    private static BetaToolUnion Ferramenta(DefinicaoDeFerramenta definicao) => new BetaTool
    {
        Name = definicao.Nome,
        Description = definicao.Descricao,
        InputSchema = InputSchema.FromRawUnchecked(
            definicao.Esquema.EnumerateObject().ToDictionary(campo => campo.Name, campo => campo.Value.Clone())),
        Strict = true,
    };

    private static BetaContentBlockParam BlocoDeResultado(ResultadoDeFerramenta resultado) => new BetaToolResultBlockParam
    {
        ToolUseID = resultado.Id,
        Content = resultado.Conteudo,
        IsError = resultado.ComErro,
    };
}
