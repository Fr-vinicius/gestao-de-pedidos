using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Time.Testing;
using Pedidos.IntegrationTests.Suporte;
using Pedidos.Worker;
using Shouldly;

namespace Pedidos.IntegrationTests.Mensageria;

[Collection(ColecaoDeBanco.Nome)]
public sealed class SaudeDoWorkerTests(BancoFixture banco)
{
    private static readonly TimeSpan IntervaloDoBatimento = ArquivoDeBatimento.Intervalo;

    // O healthcheck do contêiner do worker é o --healthcheck, que lê o batimento renovado pelo worker em execução.
    [Fact]
    public async Task Worker_saudavel_renova_o_batimento_e_com_o_RabbitMQ_fora_do_ar_fica_indisponivel()
    {
        await using var broker = BancoFixture.CriarBroker();
        await broker.StartAsync();
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, relogio, broker: BancoFixture.BrokerDe(broker));

        await Esperar.AteAsync(
            "o batimento em dia",
            () => VerificacaoDeSaude.Executar(worker.Batimento, TimeProvider.System) == 0,
            aCadaVolta: () => relogio.Advance(IntervaloDoBatimento));
        worker.Consumindo.ShouldBeTrue();

        await broker.StopAsync();

        await Esperar.AteAsync(
            "o batimento apagado",
            () => VerificacaoDeSaude.Executar(worker.Batimento, TimeProvider.System) == 1,
            aCadaVolta: () => relogio.Advance(IntervaloDoBatimento));
        var relatorio = await worker.Servicos.GetRequiredService<HealthCheckService>().CheckHealthAsync();
        relatorio.Entries["rabbitmq"].Status.ShouldBe(HealthStatus.Unhealthy);
        relatorio.Entries["consumo-de-pedidos"].Status.ShouldBe(HealthStatus.Unhealthy);
        relatorio.Entries["postgres"].Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public void Batimento_ausente_ou_velho_e_worker_indisponivel()
    {
        var arquivo = new ArquivoDeBatimento(Path.Combine(Path.GetTempPath(), $"pedidos-worker-teste-{Guid.NewGuid():N}"));
        var agora = DateTimeOffset.UtcNow;

        VerificacaoDeSaude.Executar(arquivo, new FakeTimeProvider(agora)).ShouldBe(1);

        File.WriteAllText(arquivo.Caminho, string.Empty);
        try
        {
            File.SetLastWriteTimeUtc(arquivo.Caminho, agora.UtcDateTime);
            VerificacaoDeSaude.Executar(arquivo, new FakeTimeProvider(agora + ArquivoDeBatimento.Validade)).ShouldBe(0);
            VerificacaoDeSaude.Executar(arquivo, new FakeTimeProvider(agora + ArquivoDeBatimento.Validade + TimeSpan.FromSeconds(1))).ShouldBe(1);
        }
        finally
        {
            File.Delete(arquivo.Caminho);
        }
    }
}
