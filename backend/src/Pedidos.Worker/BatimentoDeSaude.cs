using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pedidos.Worker;

/// <summary>
/// Roda as verificações de saúde do worker (banco, broker e consumo) a cada poucos segundos e renova o
/// arquivo de batimento só quando todas passam. Assim o healthcheck do contêiner não abre porta nem
/// conexão nova: lê o resultado que o próprio worker produziu.
/// </summary>
public sealed partial class BatimentoDeSaude(
    HealthCheckService verificacoes,
    ArquivoDeBatimento arquivo,
    TimeProvider relogio,
    ILogger<BatimentoDeSaude> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(ArquivoDeBatimento.Intervalo, relogio);

        do
        {
            var relatorio = await verificacoes.CheckHealthAsync(stoppingToken);
            if (relatorio.Status == HealthStatus.Healthy)
            {
                await File.WriteAllTextAsync(arquivo.Caminho, relogio.GetUtcNow().ToString("O"), stoppingToken);
            }
            else
            {
                // Apagar em vez de só não renovar: o contêiner fica indisponível na próxima consulta, sem esperar a validade.
                File.Delete(arquivo.Caminho);
                var comFalha = relatorio.Entries
                    .Where(entrada => entrada.Value.Status != HealthStatus.Healthy)
                    .Select(entrada => entrada.Key);
                WorkerIndisponivel(logger, string.Join(", ", comFalha));
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Worker indisponível. Verificações com falha: {Verificacoes}.")]
    private static partial void WorkerIndisponivel(ILogger logger, string verificacoes);
}
