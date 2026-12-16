using System.Diagnostics.Metrics;

namespace Pedidos.Application.Pedidos;

/// <summary>
/// As medidas do ciclo de vida dos pedidos: quantos foram criados, quantos chegaram a Finalizado e
/// quanto tempo cada um levou de Pendente a Finalizado. Os instrumentos são do próprio .NET, sem
/// atributo nenhum: conta, cliente e produto ficam fora, para a medida não identificar ninguém.
/// </summary>
public sealed class MetricasDePedidos
{
    public const string Medidor = "Pedidos.Application";

    public const string Criados = "pedidos.criados";
    public const string Finalizados = "pedidos.finalizados";
    public const string TempoDeProcessamento = "pedidos.tempo_de_processamento";

    // O processamento leva os 5 segundos da espera e um pouco mais. Os limites padrão (0, 5, 10, 25...)
    // poriam quase todos os pedidos na mesma faixa.
    private static readonly IReadOnlyList<double> FaixasEmSegundos = [5, 5.5, 6, 7.5, 10, 15, 30, 60, 120, 300];

    private readonly Counter<long> _criados;
    private readonly Counter<long> _finalizados;
    private readonly Histogram<double> _tempoDeProcessamento;

    public MetricasDePedidos(IMeterFactory medidores)
    {
        var medidor = medidores.Create(Medidor);

        _criados = medidor.CreateCounter<long>(Criados, "{pedido}", "Pedidos criados.");
        _finalizados = medidor.CreateCounter<long>(Finalizados, "{pedido}", "Pedidos que chegaram a Finalizado.");
        _tempoDeProcessamento = medidor.CreateHistogram(
            TempoDeProcessamento,
            "s",
            "Tempo de cada pedido entre a criação (Pendente) e o Finalizado.",
            tags: null,
            new InstrumentAdvice<double> { HistogramBucketBoundaries = FaixasEmSegundos });
    }

    public void PedidoCriado() => _criados.Add(1);

    public void PedidoFinalizado(TimeSpan desdeACriacao)
    {
        _finalizados.Add(1);
        _tempoDeProcessamento.Record(desdeACriacao.TotalSeconds);
    }
}
