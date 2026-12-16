using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Application.Identidade;

namespace Pedidos.Infrastructure.Identidade;

internal static class IdentidadeServiceCollectionExtensions
{
    public static IServiceCollection AddIdentidade(this IServiceCollection services)
    {
        // A chave é conferida na subida: sem chave, ou com chave curta, a aplicação não sobe.
        services.AddOptions<OpcoesDeJwt>()
            .Configure<IConfiguration>((opcoes, configuracao) =>
            {
                var secao = configuracao.GetSection(OpcoesDeJwt.Secao);
                opcoes.SigningKey = secao[nameof(OpcoesDeJwt.SigningKey)] ?? string.Empty;
                opcoes.Issuer = secao[nameof(OpcoesDeJwt.Issuer)] ?? string.Empty;
                opcoes.Audience = secao[nameof(OpcoesDeJwt.Audience)] ?? string.Empty;
            })
            .Validate(
                opcoes => opcoes.ChaveTemTamanhoMinimo,
                $"{OpcoesDeJwt.Secao}:{nameof(OpcoesDeJwt.SigningKey)} precisa de no mínimo {OpcoesDeJwt.TamanhoMinimoDaChaveEmBytes} bytes.")
            .Validate(
                opcoes => !string.IsNullOrWhiteSpace(opcoes.Issuer) && !string.IsNullOrWhiteSpace(opcoes.Audience),
                $"{OpcoesDeJwt.Secao}:{nameof(OpcoesDeJwt.Issuer)} e {OpcoesDeJwt.Secao}:{nameof(OpcoesDeJwt.Audience)} são obrigatórios.")
            .ValidateOnStart();

        // O hash falso do login é calculado uma vez, e o emissor não guarda estado de requisição.
        services.AddSingleton<IHashDeSenha, HashDeSenha>();
        services.AddSingleton<IEmissorDeTokens, EmissorDeTokens>();

        return services;
    }
}
