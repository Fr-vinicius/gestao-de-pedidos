using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Pedidos.IntegrationTests.Suporte;

namespace Pedidos.GoldenTests.Formato;

/// <summary>
/// A API de verdade com o relógio parado num instante fixo, para toda data da resposta (criação,
/// validade do token, cookie, histórico) sair igual em toda execução. O teste anda o relógio quando
/// quer que duas coisas aconteçam em instantes diferentes.
/// </summary>
internal static class RelogioDaApi
{
    /// <summary>O instante dos exemplos de docs/API.md.</summary>
    public static readonly DateTimeOffset Inicio = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);

    public static FakeTimeProvider NovoRelogio() => new(Inicio);

    public static WebApplicationFactory<Program> ComRelogio(this WebApplicationFactory<Program> api, FakeTimeProvider relogio) =>
        api.WithWebHostBuilder(builder => builder.ConfigureTestServices(servicos =>
        {
            servicos.AddSingleton<TimeProvider>(relogio);

            // A validade do access token é conferida pelo relógio do sistema, e o token emitido em 17/12/2026
            // seria recusado em qualquer outro dia. Aqui ela é conferida pelo mesmo relógio que emitiu o
            // token, com a mesma tolerância. Emissor, audiência e assinatura continuam conferidos.
            servicos.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, bearer =>
                bearer.TokenValidationParameters.LifetimeValidator = (inicio, fim, _, parametros) =>
                {
                    var agora = relogio.GetUtcNow().UtcDateTime;
                    return inicio <= agora + parametros.ClockSkew && fim > agora - parametros.ClockSkew;
                });
        }));
}
