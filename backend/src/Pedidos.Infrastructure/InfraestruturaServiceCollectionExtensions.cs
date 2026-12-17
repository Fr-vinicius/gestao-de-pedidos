using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Application.Identidade;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.ProcessarPedido;
using Pedidos.Infrastructure.IA;
using Pedidos.Infrastructure.Identidade;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.Infrastructure.Persistencia;
using Pedidos.Infrastructure.Persistencia.Plataforma;

namespace Pedidos.Infrastructure;

public static class InfraestruturaServiceCollectionExtensions
{
    private const string ConexaoDaAplicacao = "App";
    private const string ConexaoDoPublicador = "Outbox";
    private const string EsperaDoProcessamentoEmSegundos = "Processamento:EsperaSegundos";

    private const string SufixoDeCasoDeUso = "Handler";

    /// <summary>
    /// Tudo o que a API precisa abaixo dela, num registro só: os casos de uso e as implementações das
    /// portas (persistência, repositórios, hash e tokens, provedor de IA), a conexão com o broker, o
    /// publicador do outbox e o consumidor dos avisos de status. Quem chama registra a conta e o usuário
    /// da sessão, e o distribuidor que leva os avisos às conexões abertas.
    /// </summary>
    public static IServiceCollection AddInfraestrutura(this IServiceCollection services, IConfiguration configuracao) =>
        services
            .AddPersistencia(ConexaoObrigatoria(configuracao, ConexaoDaAplicacao))
            .AddIdentidade()
            .AddCasosDeUso()
            .AddPerguntas()
            .AddEsperaDoProcessamento(configuracao)
            .AddMensageria()
            .AddPublicadorDoOutbox(ConexaoObrigatoria(configuracao, ConexaoDoPublicador))
            .AddConsumidorDeStatus();

    /// <summary>
    /// Tudo o que o worker precisa: o caso de uso ProcessarPedido, com a persistência e a conta da
    /// mensagem na sessão, o consumidor da fila e a limpeza das Idempotency-Keys vencidas.
    /// </summary>
    public static IServiceCollection AddProcessamentoDePedidos(this IServiceCollection services, IConfiguration configuracao)
    {
        services.AddScoped<ProcessarPedidoHandler>();
        services.AddSingleton<MetricasDePedidos>();
        services.AddSingleton<LimpezaDeChavesVencidas>();
        services.AddHostedService(provedor => provedor.GetRequiredService<LimpezaDeChavesVencidas>());

        return services
            .AddPersistencia(ConexaoObrigatoria(configuracao, ConexaoDaAplicacao))
            .AddEsperaDoProcessamento(configuracao)
            .AddMensageria()
            .AddConsumidorDePedidos();
    }

    private static string ConexaoObrigatoria(IConfiguration configuracao, string nome)
    {
        var conexao = configuracao.GetConnectionString(nome);

        return string.IsNullOrWhiteSpace(conexao)
            ? throw new InvalidOperationException($"ConnectionStrings:{nome} não foi definida.")
            : conexao;
    }

    // Todo caso de uso é uma classe "...Handler" da aplicação: caso de uso novo não pede linha nova aqui.
    private static IServiceCollection AddCasosDeUso(this IServiceCollection services)
    {
        var casosDeUso = typeof(Application.ReferenciaDoAssembly).Assembly.GetTypes()
            .Where(tipo => tipo is { IsClass: true, IsAbstract: false }
                && tipo.Name.EndsWith(SufixoDeCasoDeUso, StringComparison.Ordinal));

        foreach (var casoDeUso in casosDeUso)
        {
            services.AddScoped(casoDeUso);
        }

        services.AddScoped<AberturaDeSessao>();
        services.AddSingleton<MetricasDePedidos>();

        return services;
    }

    // O caso de uso ProcessarPedido também é registrado na API, pela varredura acima, e por isso as duas pontas conhecem a espera.
    private static IServiceCollection AddEsperaDoProcessamento(this IServiceCollection services, IConfiguration configuracao)
    {
        var segundos = configuracao.GetValue<int?>(EsperaDoProcessamentoEmSegundos);
        if (segundos is < 0)
        {
            throw new InvalidOperationException($"{EsperaDoProcessamentoEmSegundos} não pode ser negativo.");
        }

        return services.AddSingleton(segundos is { } valor
            ? new EsperaDoProcessamento(TimeSpan.FromSeconds(valor))
            : EsperaDoProcessamento.Padrao);
    }
}
