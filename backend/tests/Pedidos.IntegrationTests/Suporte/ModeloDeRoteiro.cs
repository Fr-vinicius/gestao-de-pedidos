using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.ResponderPergunta;
using Pedidos.Domain.Comum;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// O provedor falso dos testes: para cada pergunta, um roteiro fixo de voltas (pedir ferramentas,
/// responder, recusar, cortar, falhar). Nada sai da máquina. Grava cada conversa, com o que recebeu em
/// cada volta, para o teste conferir a sequência. Pergunta sem roteiro recebe a resposta fora do escopo;
/// acabado o roteiro, o último passo se repete.
/// </summary>
public sealed class ModeloDeRoteiro(FakeTimeProvider? relogio = null) : IModeloDeLinguagem
{
    private readonly Dictionary<string, PassoDoRoteiro[]> _roteiros = new(StringComparer.Ordinal);
    private readonly List<ConversaDeRoteiro> _conversas = [];
    private readonly Lock _trava = new();

    public IReadOnlyList<ConversaDeRoteiro> Conversas
    {
        get
        {
            lock (_trava)
            {
                return [.. _conversas];
            }
        }
    }

    public bool Ativo => true;

    public ModeloDeRoteiro Quando(string pergunta, params PassoDoRoteiro[] passos)
    {
        _roteiros[pergunta] = passos;
        return this;
    }

    public Resultado<IConversaComModelo> IniciarConversa(InstrucoesDaConversa instrucoes)
    {
        var passos = _roteiros.GetValueOrDefault(instrucoes.Pergunta) ?? [PassoDoRoteiro.Responder(PromptDoSistema.ForaDoEscopo)];
        var conversa = new ConversaDeRoteiro(instrucoes, passos, relogio);

        lock (_trava)
        {
            _conversas.Add(conversa);
        }

        return Resultado.Ok<IConversaComModelo>(conversa);
    }
}

/// <summary>Uma volta do roteiro: o que o modelo falso devolve, a partir dos resultados que recebeu, e quanto ele demora.</summary>
public sealed record PassoDoRoteiro(Func<IReadOnlyList<JsonElement>, int, Resultado<VoltaDoModelo>> Devolver, TimeSpan Demora)
{
    private static readonly UsoDeTokens UsoDeUmaVolta = new(1000, 50);

    public static PassoDoRoteiro PedirFerramentas(params (string Nome, object Argumentos)[] pedidos) =>
        new((_, volta) => Volta(
            FimDaVolta.Ferramentas,
            string.Empty,
            [.. pedidos.Select((pedido, indice) => new PedidoDeFerramenta($"ferramenta_{volta}_{indice + 1}", pedido.Nome, JsonSerializer.SerializeToElement(pedido.Argumentos)))]),
            TimeSpan.Zero);

    /// <summary>Responde com um texto montado dos resultados recebidos, como o modelo repete os números.</summary>
    public static PassoDoRoteiro Responder(Func<IReadOnlyList<JsonElement>, string> texto) =>
        new((resultados, _) => Volta(FimDaVolta.Resposta, texto(resultados), []), TimeSpan.Zero);

    public static PassoDoRoteiro Responder(string texto) => Responder(_ => texto);

    public static PassoDoRoteiro Recusar() => new((_, _) => Volta(FimDaVolta.Recusa, string.Empty, []), TimeSpan.Zero);

    public static PassoDoRoteiro Cortar() => new((_, _) => Volta(FimDaVolta.Cortada, "Hoje foram cria", []), TimeSpan.Zero);

    public static PassoDoRoteiro Falhar(ErroDeDominio erro) => new((_, _) => erro, TimeSpan.Zero);

    /// <summary>O mesmo passo, mas andando o relógio falso antes de devolver, como um provedor lento.</summary>
    public PassoDoRoteiro Demorando(TimeSpan demora) => this with { Demora = demora };

    private static Resultado<VoltaDoModelo> Volta(FimDaVolta fim, string texto, IReadOnlyList<PedidoDeFerramenta> pedidos) =>
        Resultado.Ok(new VoltaDoModelo(fim, texto, pedidos, UsoDeUmaVolta));
}

/// <summary>O que a conversa recebeu numa volta e o que devolveu.</summary>
public sealed record VoltaGravada(IReadOnlyList<ResultadoDeFerramenta> Recebido, TimeSpan Prazo, Resultado<VoltaDoModelo> Devolvido);

public sealed class ConversaDeRoteiro(InstrucoesDaConversa instrucoes, PassoDoRoteiro[] passos, FakeTimeProvider? relogio) : IConversaComModelo
{
    private readonly List<VoltaGravada> _voltas = [];

    public InstrucoesDaConversa Instrucoes => instrucoes;

    public IReadOnlyList<VoltaGravada> Voltas => _voltas;

    public Task<Resultado<VoltaDoModelo>> EnviarAsync(
        IReadOnlyList<ResultadoDeFerramenta> resultados,
        TimeSpan prazo,
        CancellationToken cancellationToken)
    {
        var passo = passos[Math.Min(_voltas.Count, passos.Length - 1)];
        if (passo.Demora > TimeSpan.Zero)
        {
            (relogio ?? throw new InvalidOperationException("O passo demora, e o roteiro foi criado sem relógio falso.")).Advance(passo.Demora);
        }

        var lidos = resultados.Select(resultado => JsonSerializer.Deserialize<JsonElement>(resultado.Conteudo)).ToList();
        var devolvido = passo.Devolver(lidos, _voltas.Count + 1);
        _voltas.Add(new VoltaGravada([.. resultados], prazo, devolvido));

        return Task.FromResult(devolvido);
    }
}
