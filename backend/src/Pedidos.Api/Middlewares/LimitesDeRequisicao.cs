using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Pedidos.Infrastructure.Identidade;

namespace Pedidos.Api.Middlewares;

public static class LimitesDeRequisicao
{
    public const string Login = "login";
    public const string Cadastro = "cadastro";

    private static readonly TimeSpan Janela = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddLimitesDeRequisicao(this IServiceCollection services)
    {
        services.AddOptions<OpcoesDeLimites>()
            .BindConfiguration(OpcoesDeLimites.Secao)
            .Validate(
                limites => limites is { LoginPorMinuto: > 0, CadastroPorMinuto: > 0, GeralPorMinuto: > 0 },
                $"{OpcoesDeLimites.Secao} precisa dos três limites, todos maiores que zero.")
            .ValidateOnStart();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<OpcoesDeLimites>>((limitador, opcoes) =>
        {
            var limites = opcoes.Value;

            limitador.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limitador.OnRejected = InformarQuandoTentarDeNovo;

            // Login e cadastro são por IP: quem tenta ainda não tem usuário.
            limitador.AddPolicy(Login, http => PorMinuto(IpDe(http), limites.LoginPorMinuto));
            limitador.AddPolicy(Cadastro, http => PorMinuto(IpDe(http), limites.CadastroPorMinuto));

            // O limite geral vale para todas as rotas, somado aos dois acima: por usuário quando há
            // sessão, por IP quando não há (é o caso da renovação de sessão).
            limitador.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
                http => PorMinuto(UsuarioDe(http) ?? IpDe(http), limites.GeralPorMinuto));
        });

        return services;
    }

    private static RateLimitPartition<string> PorMinuto(string chave, int limite) =>
        RateLimitPartition.GetFixedWindowLimiter(
            chave,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = Janela });

    private static string? UsuarioDe(HttpContext http) =>
        http.User.FindFirstValue(ClaimsDoAccessToken.Usuario) is { Length: > 0 } usuario ? $"usuario:{usuario}" : null;

    private static string IpDe(HttpContext http) => $"ip:{http.Connection.RemoteIpAddress}";

    // Só o cabeçalho: o corpo em ProblemDetails é escrito pelo tratamento central de erros.
    private static ValueTask InformarQuandoTentarDeNovo(OnRejectedContext contexto, CancellationToken cancellationToken)
    {
        if (contexto.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
        {
            var segundos = (int)Math.Ceiling(espera.TotalSeconds);
            contexto.HttpContext.Response.Headers.RetryAfter = segundos.ToString(CultureInfo.InvariantCulture);
        }

        return ValueTask.CompletedTask;
    }
}
