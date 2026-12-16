using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>O worker está recebendo mensagens? Com a conexão aberta e o canal de consumo fechado, não está.</summary>
internal sealed class VerificacaoDoConsumo(ConsumidorDePedidos consumidor) : IHealthCheck
{
    public const string Nome = "consumo-de-pedidos";

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(consumidor.Consumindo
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Consumo de pedidos parado."));
}
