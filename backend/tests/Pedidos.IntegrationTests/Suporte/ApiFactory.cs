using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pedidos.Application.Analises;
using Pedidos.Infrastructure.IA;
using Pedidos.Infrastructure.Mensageria;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// A API de verdade, em memória, sobre o Postgres e o RabbitMQ descartáveis da coleção. Sobe como no
/// compose (ambiente de produção), com os limites de requisição folgados para um teste não esbarrar no
/// outro, e com o módulo de perguntas desligado, como sem a chave no .env. O publicador do outbox fica
/// desligado: um teste que lê o outbox não pode disputar a linha com ele. Quem testa a publicação pela
/// API o liga com <see cref="ComPublicador"/>, e quem testa as perguntas usa <see cref="ComModelo"/>.
/// </summary>
public sealed class ApiFactory(BancoFixture banco) : WebApplicationFactory<Program>
{
    public const string OrigemPermitida = "https://pedidos.teste";
    public const string Emissor = "pedidos-api-teste";
    public const string Audiencia = "pedidos-web-teste";

    // Chave de um servidor que nasce e morre com a execução dos testes.
    public const string ChaveDeTeste = "chave-de-teste-chave-de-teste-chave-de-teste";

    public LogsCapturados Logs { get; } = new();

    /// <summary>A mesma API, com o provedor de IA trocado pelo modelo falso de roteiro fixo.</summary>
    public WebApplicationFactory<Program> ComModelo(IModeloDeLinguagem modelo) =>
        WithWebHostBuilder(api => api.ConfigureTestServices(servicos => servicos.AddSingleton(modelo)));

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

        // Sem chave, sempre: uma ANTHROPIC_API_KEY na máquina de quem roda os testes nunca liga o provedor de verdade.
        builder.UseSetting(OpcoesDaIa.VariavelDaChave, string.Empty);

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
