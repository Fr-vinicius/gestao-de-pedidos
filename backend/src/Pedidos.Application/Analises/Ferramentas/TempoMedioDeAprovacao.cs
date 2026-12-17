using System.Text.Json;
using Pedidos.Domain.Comum;
using static Pedidos.Application.Analises.Ferramentas.CamposDeArgumento;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// "Aprovar" é ir de Pendente a Finalizado: o tempo sai do histórico de status de cada pedido, e não da
/// data de atualização, que mudaria com qualquer outra gravação.
/// </summary>
public sealed class TempoMedioDeAprovacao(IConsultaDeAnalises consulta, CalendarioDeAnalise calendario) : IFerramentaDeAnalise
{
    public const string Nome = "tempo_medio_aprovacao";

    public DefinicaoDeFerramenta Definicao { get; } = new(
        Nome,
        "Tempo médio para aprovar os pedidos criados no período: do status Pendente ao Finalizado. Considera só os pedidos já finalizados e diz quantos foram.",
        Esquema([Periodo], CamposDoPeriodo()));

    public async Task<Resultado<object>> ExecutarAsync(JsonElement argumentos, CancellationToken cancellationToken)
    {
        var leitor = new LeitorDeArgumentos(argumentos, Definicao);
        var intervalo = leitor.Periodo(calendario);
        if (leitor.Erro is { } erro)
        {
            return erro;
        }

        var tempo = await consulta.MedirAprovacaoAsync(intervalo, cancellationToken);

        return Resultado.Ok<object>(new
        {
            media_segundos = tempo.MediaEmSegundos is { } media ? (long?)Math.Round(media) : null,
            media_formatada = tempo.MediaEmSegundos is { } segundos ? FormatoPtBr.Duracao(segundos) : null,
            quantidade = tempo.Quantidade,
        });
    }
}
