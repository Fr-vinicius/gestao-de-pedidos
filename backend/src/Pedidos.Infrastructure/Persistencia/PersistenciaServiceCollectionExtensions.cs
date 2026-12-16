using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pedidos.Application.Comum;
using Pedidos.Application.Identidade;
using Pedidos.Application.Identidade.ObterSessaoAtual;
using Pedidos.Infrastructure.Persistencia.Consultas;
using Pedidos.Infrastructure.Persistencia.Interceptors;
using Pedidos.Infrastructure.Persistencia.Repositorios;

namespace Pedidos.Infrastructure.Persistencia;

public static class PersistenciaServiceCollectionExtensions
{
    /// <summary>
    /// Registra o contexto com os interceptors de conta e de outbox, e o que a aplicação usa para
    /// ler e gravar: repositórios, consultas e a unidade de trabalho. Quem chama registra a
    /// implementação de <see cref="IContaAtual"/>.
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

        services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
        services.AddScoped<TravaPorChave>();
        services.AddSingleton<IGeradorDeId, GeradorDeId>();

        services.AddScoped<IContaRepository, ContaRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IConsultaDeSessaoAtual, ConsultaDeSessaoAtual>();

        return services;
    }

    internal static DbContextOptionsBuilder UsarPostgres(this DbContextOptionsBuilder opcoes, string connectionString) =>
        opcoes
            .UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", Esquemas.Plataforma))
            .UseSnakeCaseNamingConvention();
}
