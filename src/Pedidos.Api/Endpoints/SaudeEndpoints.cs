using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Pedidos.Api.Endpoints;

public static class SaudeEndpoints
{
    public const string RotaDeVida = "/health/live";
    public const string RotaDeProntidao = "/health/ready";
    public const string TagDeProntidao = "ready";

    public static IEndpointRouteBuilder MapSaude(this IEndpointRouteBuilder rotas)
    {
        // Vida não roda nenhum check: dependência fora do ar tira a instância do tráfego, mas não deve reiniciar o processo.
        rotas.MapHealthChecks(RotaDeVida, new HealthCheckOptions { Predicate = _ => false });

        rotas.MapHealthChecks(RotaDeProntidao, new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(TagDeProntidao),
        });

        return rotas;
    }
}
