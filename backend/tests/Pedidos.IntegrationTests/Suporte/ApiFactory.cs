using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// A API de verdade, em memória, sobre o Postgres descartável da coleção. Sobe como no compose
/// (ambiente de produção), com os limites de requisição folgados para um teste não esbarrar no outro.
/// </summary>
public sealed class ApiFactory(BancoFixture banco) : WebApplicationFactory<Program>
{
    public const string OrigemPermitida = "https://pedidos.teste";
    public const string Emissor = "pedidos-api-teste";
    public const string Audiencia = "pedidos-web-teste";

    // Chave de um servidor que nasce e morre com a execução dos testes.
    public const string ChaveDeTeste = "chave-de-teste-chave-de-teste-chave-de-teste";

    public LogsCapturados Logs { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");

        builder.UseSetting("ConnectionStrings:App", banco.ConexaoDaAplicacao);
        builder.UseSetting("Jwt:SigningKey", ChaveDeTeste);
        builder.UseSetting("Jwt:Issuer", Emissor);
        builder.UseSetting("Jwt:Audience", Audiencia);
        builder.UseSetting("Sessao:OrigensPermitidas:0", OrigemPermitida);
        builder.UseSetting("LimitesDeRequisicao:LoginPorMinuto", "1000");
        builder.UseSetting("LimitesDeRequisicao:CadastroPorMinuto", "1000");
        builder.UseSetting("LimitesDeRequisicao:GeralPorMinuto", "10000");

        builder.ConfigureServices(servicos => servicos.AddSingleton<ILoggerProvider>(Logs));
    }
}
