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
    public const string TempoReal = "tempo-real";
    public const string Perguntas = "perguntas";

    private static readonly TimeSpan Janela = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddLimitesDeRequisicao(this IServiceCollection services)
    {
        services.AddOptions<OpcoesDeLimites>()
            .BindConfiguration(OpcoesDeLimites.Secao)
            .Validate(
                limites => limites is
                {
                    LoginPorMinuto: > 0,
                    CadastroPorMinuto: > 0,
                    GeralPorMinuto: > 0,
                    ConexoesDeTempoRealPorUsuario: > 0,
                    PerguntasPorMinuto: > 0,
                },
                $"{OpcoesDeLimites.Secao} precisa dos cinco limites, todos maiores que zero.")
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

            // Conta conexões abertas, e não requisições: a vaga fica presa enquanto o stream durar e
            // volta quando ele termina. Sem fila de espera: acima do limite, 429 na hora.
            limitador.AddPolicy(TempoReal, http => RateLimitPartition.GetConcurrencyLimiter(
                UsuarioDe(http) ?? IpDe(http),
                _ => new ConcurrencyLimiterOptions { PermitLimit = limites.ConexoesDeTempoRealPorUsuario, QueueLimit = 0 }));

            // Cada pergunta custa chamadas ao provedor de IA: o limite é por usuário, e a rota exige sessão.
            limitador.AddPolicy(Perguntas, http => PorMinuto(UsuarioDe(http) ?? IpDe(http), limites.PerguntasPorMinuto));

            // O limite geral vale para todas as rotas, somado aos de cima: por usuário quando há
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
