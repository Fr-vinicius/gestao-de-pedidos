using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pedidos.Infrastructure.Mensageria;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// A API de verdade, em memória, sobre o Postgres e o RabbitMQ descartáveis da coleção. Sobe como no
/// compose (ambiente de produção), com os limites de requisição folgados para um teste não esbarrar no
/// outro. O publicador do outbox fica desligado: um teste que lê o outbox não pode disputar a linha
/// com ele. Quem testa a publicação pela API o liga com <see cref="ComPublicador"/>.
/// </summary>
public sealed class ApiFactory(BancoFixture banco) : WebApplicationFactory<Program>
{
    public const string OrigemPermitida = "https://pedidos.teste";
    public const string Emissor = "pedidos-api-teste";
    public const string Audiencia = "pedidos-web-teste";

    // Chave de um servidor que nasce e morre com a execução dos testes.
    public const string ChaveDeTeste = "chave-de-teste-chave-de-teste-chave-de-teste";

    public LogsCapturados Logs { get; } = new();

    /// <summary>A mesma API, com o publicador do outbox rodando como no compose.</summary>
    public WebApplicationFactory<Program> ComPublicador() =>
        WithWebHostBuilder(api => api.ConfigureTestServices(servicos => servicos.AddHostedService<PublicadorDoOutbox>()));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");

        builder.UseSetting("ConnectionStrings:App", banco.ConexaoDaAplicacao);
        builder.UseSetting("ConnectionStrings:Outbox", banco.ConexaoDoPublicador);
        builder.UseSetting("Jwt:SigningKey", ChaveDeTeste);
        builder.UseSetting("Jwt:Issuer", Emissor);
        builder.UseSetting("Jwt:Audience", Audiencia);
        builder.UseSetting("Sessao:OrigensPermitidas:0", OrigemPermitida);
        builder.UseSetting("LimitesDeRequisicao:LoginPorMinuto", "1000");
        builder.UseSetting("LimitesDeRequisicao:CadastroPorMinuto", "1000");
        builder.UseSetting("LimitesDeRequisicao:GeralPorMinuto", "10000");

        foreach (var (chave, valor) in BancoFixture.ConfiguracaoDo(banco.Broker))
        {
            builder.UseSetting(chave, valor);
        }

        builder.ConfigureServices(servicos => servicos.AddSingleton<ILoggerProvider>(Logs));
        builder.ConfigureTestServices(servicos => servicos.Remove(servicos.Single(EOPublicador)));
    }

    private static bool EOPublicador(ServiceDescriptor descritor) =>
        descritor.ServiceType == typeof(IHostedService) && descritor.ImplementationType == typeof(PublicadorDoOutbox);
}
