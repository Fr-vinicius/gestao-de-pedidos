using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Pedidos.Infrastructure.Mensageria;

internal static class MensageriaServiceCollectionExtensions
{
    /// <summary>
    /// A conexão com o broker, a topologia e a verificação de saúde do broker, comuns à API e ao worker.
    /// Sem endereço ou sem usuário, a aplicação não sobe.
    /// </summary>
    public static IServiceCollection AddMensageria(this IServiceCollection services)
    {
        services.AddOptions<OpcoesDoRabbitMq>()
            .Configure<IConfiguration>((opcoes, configuracao) =>
            {
                var secao = configuracao.GetSection(OpcoesDoRabbitMq.Secao);
                opcoes.Host = secao[nameof(OpcoesDoRabbitMq.Host)] ?? string.Empty;
                opcoes.Port = secao.GetValue(nameof(OpcoesDoRabbitMq.Port), opcoes.Port);
                opcoes.Usuario = secao[nameof(OpcoesDoRabbitMq.Usuario)] ?? string.Empty;
                opcoes.Senha = secao[nameof(OpcoesDoRabbitMq.Senha)] ?? string.Empty;

                // Lido à mão: o binder somaria a lista configurada à lista padrão, em vez de trocar uma pela outra.
                if (secao.GetSection(nameof(OpcoesDoRabbitMq.EsperasDeRetry)).Get<TimeSpan[]>() is { Length: > 0 } esperas)
                {
                    opcoes.EsperasDeRetry = esperas;
                }
            })
            .Validate(
                opcoes => !string.IsNullOrWhiteSpace(opcoes.Host) && !string.IsNullOrWhiteSpace(opcoes.Usuario),
                $"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.Host)} e {OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.Usuario)} são obrigatórios.")
            .Validate(
                opcoes => opcoes.EsperasDeRetry.Count == Topologia.FilasDeRetry.Count,
                $"{OpcoesDoRabbitMq.Secao}:{nameof(OpcoesDoRabbitMq.EsperasDeRetry)} precisa de uma espera por fila de retry.")
            .ValidateOnStart();

        services.AddSingleton<ConexaoDoRabbitMq>();
        services.AddSingleton<Topologia>();
        services.AddMetrics();
        services.AddSingleton<MetricasDaMensageria>();

        // Broker que não responde no prazo conta como fora do ar, como o banco.
        services.AddHealthChecks().AddCheck<VerificacaoDoRabbitMq>(
            VerificacaoDoRabbitMq.Nome,
            timeout: VerificacaoDoRabbitMq.TempoLimite);

        return services;
    }

    public static IServiceCollection AddPublicadorDoOutbox(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton(_ => new BancoDoOutbox(connectionString));
        services.AddHostedService<PublicadorDoOutbox>();

        return services;
    }

    /// <summary>Na API: o consumidor da fila da instância. O distribuidor dos avisos é registrado por quem segura as conexões.</summary>
    public static IServiceCollection AddConsumidorDeStatus(this IServiceCollection services)
    {
        services.AddSingleton<ConsumidorDeStatus>();
        services.AddHostedService(provedor => provedor.GetRequiredService<ConsumidorDeStatus>());

        return services;
    }

    public static IServiceCollection AddConsumidorDePedidos(this IServiceCollection services)
    {
        services.AddScoped<ContaDaMensagem>();
        services.AddScoped<Application.Comum.IContaAtual>(provedor => provedor.GetRequiredService<ContaDaMensagem>());

        services.AddSingleton<ConsumidorDePedidos>();
        services.AddHostedService(provedor => provedor.GetRequiredService<ConsumidorDePedidos>());
        services.AddHealthChecks().AddCheck<VerificacaoDoConsumo>(VerificacaoDoConsumo.Nome);

        return services;
    }
}
