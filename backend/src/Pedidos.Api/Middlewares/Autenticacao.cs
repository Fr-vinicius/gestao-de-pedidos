using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Pedidos.Application.Comum;
using Pedidos.Infrastructure.Identidade;

namespace Pedidos.Api.Middlewares;

public static class Autenticacao
{
    public static IServiceCollection AddAutenticacao(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcoesDeJwt>>((bearer, jwt) =>
            {
                // Sem isto o framework renomeia "sub" para um nome longo do WS-Federation.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = jwt.Value.CriarParametrosDeValidacao();
            });

        // Toda rota exige sessão. As públicas se declaram uma a uma, com AllowAnonymous.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddOptions<OpcoesDeSessao>()
            .BindConfiguration(OpcoesDeSessao.Secao)
            .Validate(
                sessao => sessao.OrigensPermitidas.Length > 0 && !sessao.OrigensPermitidas.Any(string.IsNullOrWhiteSpace),
                $"{OpcoesDeSessao.Secao}:{nameof(OpcoesDeSessao.OrigensPermitidas)} precisa de ao menos uma origem.")
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddScoped<SessaoDoToken>();
        services.AddScoped<IContaAtual>(provedor => provedor.GetRequiredService<SessaoDoToken>());
        services.AddScoped<IUsuarioAtual>(provedor => provedor.GetRequiredService<SessaoDoToken>());

        return services;
    }
}
