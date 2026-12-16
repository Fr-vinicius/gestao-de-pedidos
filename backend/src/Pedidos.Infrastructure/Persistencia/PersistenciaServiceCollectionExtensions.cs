using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pedidos.Infrastructure.Persistencia.Interceptors;

namespace Pedidos.Infrastructure.Persistencia;

public static class PersistenciaServiceCollectionExtensions
{
    /// <summary>
    /// Registra o contexto com os interceptors de conta e de outbox. Quem chama registra a
    /// implementação de <see cref="Application.Comum.IContaAtual"/>.
    /// </summary>
    public static IServiceCollection AddPersistencia(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ContaNaConexaoInterceptor>();
        services.AddScoped<EventosNoOutboxInterceptor>();
        services.AddScoped<IsolamentoPorContaInterceptor>();

        // A ordem importa: o interceptor de eventos cria as mensagens do outbox, e o de conta confere também essas linhas.
        services.AddDbContext<PedidosDbContext>((provedor, opcoes) => opcoes
            .UsarPostgres(connectionString)
            .AddInterceptors(
                provedor.GetRequiredService<ContaNaConexaoInterceptor>(),
                provedor.GetRequiredService<EventosNoOutboxInterceptor>(),
                provedor.GetRequiredService<IsolamentoPorContaInterceptor>()));

        return services;
    }

    internal static DbContextOptionsBuilder UsarPostgres(this DbContextOptionsBuilder opcoes, string connectionString) =>
        opcoes
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", Esquemas.Plataforma))
            .UseSnakeCaseNamingConvention();
}
