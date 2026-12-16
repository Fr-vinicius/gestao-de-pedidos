using System.Diagnostics.Metrics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.Worker;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// O worker de verdade, montado pelo mesmo registro do Program, sobre o banco e o broker da coleção
/// e com o relógio do teste. Cada instância é um processo de worker: parar uma e subir outra é o
/// worker caindo e voltando.
/// </summary>
public sealed class WorkerDeTeste : IAsyncDisposable
{
    private readonly IHost _host;

    private WorkerDeTeste(IHost host, LogsCapturados logs, ArquivoDeBatimento batimento)
    {
        _host = host;
        Logs = logs;
        Batimento = batimento;
    }

    public LogsCapturados Logs { get; }

    public ArquivoDeBatimento Batimento { get; }

    public IServiceProvider Servicos => _host.Services;

    /// <summary>A fábrica de medidores deste worker: as medidas dele não se misturam com as de outro.</summary>
    public IMeterFactory Medidores => _host.Services.GetRequiredService<IMeterFactory>();

    public bool Consumindo => _host.Services.GetRequiredService<ConsumidorDePedidos>().Consumindo;

    public static async Task<WorkerDeTeste> IniciarAsync(
        BancoFixture banco,
        TimeProvider relogio,
        string? conexaoDoBanco = null,
        OpcoesDoRabbitMq? broker = null)
    {
        var construtor = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            DisableDefaults = true,
            EnvironmentName = Environments.Production,
            ApplicationName = "Pedidos.Worker",
        });

        var configuracao = BancoFixture.ConfiguracaoDo(broker ?? banco.Broker);
        configuracao["ConnectionStrings:App"] = conexaoDoBanco ?? banco.ConexaoDaAplicacao;
        construtor.Configuration.AddInMemoryCollection(configuracao);

        var logs = new LogsCapturados();
        construtor.Logging.AddProvider(logs);

        var batimento = new ArquivoDeBatimento(Path.Combine(Path.GetTempPath(), $"pedidos-worker-teste-{Guid.NewGuid():N}"));
        construtor.Services.AddSingleton(relogio);
        construtor.Services.AddWorker(construtor.Configuration, batimento);

        var host = construtor.Build();
        await host.StartAsync();

        return new WorkerDeTeste(host, logs, batimento);
    }

    /// <summary>Linhas do log sobre a mensagem: o desfecho, a falha e o destino de cada entrega.</summary>
    public IReadOnlyList<string> LogsDaMensagem(Guid messageId) =>
        [.. Logs.Linhas.Where(linha => linha.Contains(messageId.ToString(), StringComparison.Ordinal))];

    public Task PararAsync() => _host.StopAsync();

    public async ValueTask DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
        File.Delete(Batimento.Caminho);
    }
}
