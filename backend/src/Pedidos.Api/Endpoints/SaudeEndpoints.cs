using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Pedidos.Api.Endpoints.Saude;

namespace Pedidos.Api.Endpoints;

public static class SaudeEndpoints
{
    public const string RotaDeVida = "/health/live";
    public const string RotaDeProntidao = "/health/ready";

    public static IEndpointRouteBuilder MapSaude(this IEndpointRouteBuilder rotas)
    {
        // Vida não roda nenhum check: dependência fora do ar tira a instância do tráfego, mas não deve reiniciar o processo.
        rotas.MapHealthChecks(RotaDeVida, new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous()
            .DisableRateLimiting();

        // Prontidão roda todas as verificações que a infraestrutura registrou: dependência fora do ar responde 503.
        // Quem consulta é o orquestrador, sem sessão e a cada poucos segundos: fica fora do login e do limite.
        // O corpo separa banco e broker para quem lê a resposta saber qual dependência caiu.
        var prontidao = new HealthCheckOptions
        {
            ResponseWriter = (contexto, relatorio) => contexto.Response.WriteAsJsonAsync(ProntidaoResponse.De(relatorio)),
        };
        rotas.MapHealthChecks(RotaDeProntidao, prontidao)
            .AllowAnonymous()
            .DisableRateLimiting();

        return rotas;
    }
}
