using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Application.Analises;
using Pedidos.Application.Analises.Ferramentas;

namespace Pedidos.Infrastructure.IA;

public static class IaServiceCollectionExtensions
{
    /// <summary>
    /// O módulo de perguntas: o provedor, um só para a aplicação, e as ferramentas de leitura, uma por
    /// requisição, como as consultas que elas usam. Modelo fora da lista aceita não sobe, com ou sem chave.
    /// </summary>
    public static IServiceCollection AddPerguntas(this IServiceCollection services)
    {
        services.AddOptions<OpcoesDaIa>()
            .BindConfiguration(OpcoesDaIa.Secao)
            .Configure<IConfiguration>((opcoes, configuracao) => opcoes.ChaveDaApi = configuracao[OpcoesDaIa.VariavelDaChave])
            .Validate(
                opcoes => PerfilDoModelo.Aceitos.ContainsKey(opcoes.Modelo),
                $"{OpcoesDaIa.Secao}:{nameof(OpcoesDaIa.Modelo)} (IA_MODELO) aceita {string.Join(", ", PerfilDoModelo.Aceitos.Keys)}.")
            .ValidateOnStart();

        services.AddSingleton<IModeloDeLinguagem, ModeloClaude>();
        services.AddScoped<FerramentasDeAnalise>();

        return services;
    }
}
