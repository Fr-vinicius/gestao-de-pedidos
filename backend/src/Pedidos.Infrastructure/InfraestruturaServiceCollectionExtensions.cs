using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Application.Identidade;
using Pedidos.Infrastructure.Identidade;
using Pedidos.Infrastructure.Persistencia;

namespace Pedidos.Infrastructure;

public static class InfraestruturaServiceCollectionExtensions
{
    private const string ConexaoDaAplicacao = "App";

    private const string SufixoDeCasoDeUso = "Handler";

    /// <summary>
    /// Tudo o que a API precisa abaixo dela, num registro só: os casos de uso e as implementações das
    /// portas (persistência, repositórios, hash e tokens). Quem chama registra a conta e o usuário da sessão.
    /// </summary>
    public static IServiceCollection AddInfraestrutura(this IServiceCollection services, IConfiguration configuracao)
    {
        var conexao = configuracao.GetConnectionString(ConexaoDaAplicacao);
        if (string.IsNullOrWhiteSpace(conexao))
        {
            throw new InvalidOperationException($"ConnectionStrings:{ConexaoDaAplicacao} não foi definida.");
        }

        return services
            .AddPersistencia(conexao)
            .AddIdentidade()
            .AddCasosDeUso();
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

        return services;
    }
}
