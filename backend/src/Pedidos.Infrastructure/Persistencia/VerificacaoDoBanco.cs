using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// O banco responde? Roda uma consulta mínima pela mesma conexão que a aplicação usa. Falha de conexão
/// sobe como exceção, e quem roda as verificações a registra no log e marca o banco como fora do ar.
/// </summary>
internal sealed class VerificacaoDoBanco(PedidosDbContext contexto) : IHealthCheck
{
    public const string Nome = "postgres";

    public static readonly TimeSpan TempoLimite = TimeSpan.FromSeconds(3);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        await contexto.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);

        return HealthCheckResult.Healthy();
    }
}
