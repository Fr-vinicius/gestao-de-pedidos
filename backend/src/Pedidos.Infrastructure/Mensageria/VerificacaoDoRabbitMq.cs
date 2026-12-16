using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// O broker responde? Usa a mesma conexão do processo: abre se ainda não existe, e confere se está aberta.
/// Durante a recuperação automática, depois de o broker cair, a conexão está fechada e a verificação falha.
/// </summary>
internal sealed class VerificacaoDoRabbitMq(ConexaoDoRabbitMq conexao) : IHealthCheck
{
    public const string Nome = "rabbitmq";

    public static readonly TimeSpan TempoLimite = TimeSpan.FromSeconds(3);

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var aberta = await conexao.ObterAsync(cancellationToken);

        return aberta.IsOpen
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Conexão com o RabbitMQ fechada.");
    }
}
