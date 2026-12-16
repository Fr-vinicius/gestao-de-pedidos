using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pedidos.Infrastructure.Persistencia.Plataforma;

/// <summary>
/// Apaga, de hora em hora, as Idempotency-Keys vencidas de todas as contas. O worker não enxerga as
/// chaves das contas (a tabela tem RLS): quem apaga é uma função do banco, dona das tabelas, que só
/// alcança as linhas com a validade no passado.
/// </summary>
public sealed partial class LimpezaDeChavesVencidas(
    IServiceScopeFactory escopos,
    TimeProvider relogio,
    ILogger<LimpezaDeChavesVencidas> logger)
    : BackgroundService
{
    public static readonly TimeSpan Intervalo = TimeSpan.FromHours(1);

    /// <summary>Uma limpeza: devolve quantas chaves foram apagadas.</summary>
    public async Task<int> LimparAsync(CancellationToken cancellationToken)
    {
        await using var escopo = escopos.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<PedidosDbContext>();

        return await contexto.Database
            .SqlQueryRaw<int>("select plataforma.apagar_chaves_idempotencia_vencidas() as \"Value\"")
            .SingleAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo, relogio);

        do
        {
            try
            {
                ChavesApagadas(logger, await LimparAsync(stoppingToken));
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                // Uma limpeza perdida só deixa as chaves vencidas por mais uma hora: vencidas, elas já não valem.
                LimpezaFalhou(logger, erro);
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Idempotency-Keys vencidas apagadas: {Quantidade}.")]
    private static partial void ChavesApagadas(ILogger logger, int quantidade);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Limpeza das Idempotency-Keys vencidas falhou. Nova tentativa na próxima hora.")]
    private static partial void LimpezaFalhou(ILogger logger, Exception erro);
}
