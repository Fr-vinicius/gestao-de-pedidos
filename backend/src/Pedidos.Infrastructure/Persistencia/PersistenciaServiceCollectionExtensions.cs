using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pedidos.Application.Analises;
using Pedidos.Application.Catalogo;
using Pedidos.Application.Clientes;
using Pedidos.Application.Comum;
using Pedidos.Application.Identidade;
using Pedidos.Application.Identidade.ObterSessaoAtual;
using Pedidos.Application.Pedidos;
using Pedidos.Infrastructure.Observabilidade;
using Pedidos.Infrastructure.Persistencia.Consultas;
using Pedidos.Infrastructure.Persistencia.Interceptors;
using Pedidos.Infrastructure.Persistencia.Plataforma;
using Pedidos.Infrastructure.Persistencia.Repositorios;

namespace Pedidos.Infrastructure.Persistencia;

public static class PersistenciaServiceCollectionExtensions
{
    /// <summary>
    /// Registra o contexto com os interceptors de conta e de outbox, e o que a aplicação usa para
    /// ler e gravar: repositórios, consultas, idempotência, mensagens processadas e a unidade de trabalho, mais a verificação
    /// de saúde do banco. Quem chama registra a implementação de <see cref="IContaAtual"/>.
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
        services.AddScoped<TransacaoAtual>();
        services.AddScoped<TravaPorChave>();
        services.AddScoped<IRegistroDeIdempotencia, RegistroDeIdempotencia>();
        services.AddScoped<IMensagensProcessadas, MensagensProcessadas>();
        services.AddSingleton<IGeradorDeId, GeradorDeId>();

        services.AddScoped<IContaRepository, ContaRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IConsultaDeSessaoAtual, ConsultaDeSessaoAtual>();

        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IConsultaDeClientes, ConsultaDeClientes>();
        services.AddScoped<IProdutoRepository, ProdutoRepository>();
        services.AddScoped<IConsultaDeProdutos, ConsultaDeProdutos>();

        services.AddScoped<IPedidoRepository, PedidoRepository>();
        services.AddScoped<IConsultaDePedidos, ConsultaDePedidos>();

        services.AddScoped<IConsultaDeAnalises, ConsultaDeAnalises>();

        // A prontidão de quem usa este banco. Banco que não responde no prazo conta como fora do ar,
        // para a consulta de saúde não ficar presa junto com ele.
        services.AddHealthChecks().AddCheck<VerificacaoDoBanco>(
            VerificacaoDoBanco.Nome,
            timeout: VerificacaoDoBanco.TempoLimite);

        return services;
    }

    internal static DbContextOptionsBuilder UsarPostgres(this DbContextOptionsBuilder opcoes, string connectionString) =>
        opcoes
            .UseNpgsql(
                connectionString,
                npgsql => npgsql
                    .MigrationsHistoryTable("__ef_migrations_history", Esquemas.Plataforma)
                    .ConfigureDataSource(fonte => fonte.ConfigureTracing(RastreamentoDoBanco.Configurar)))
            .UseSnakeCaseNamingConvention();
}
