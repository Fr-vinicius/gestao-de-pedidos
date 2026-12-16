using System.Diagnostics.Metrics;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// As medidas da mensageria: quantas mensagens esperam no outbox, quantas voltaram pelo retry e quantas
/// foram para a DLQ. O motivo é o código do erro de domínio, <c>mensagem.invalida</c> ou o tipo da
/// exceção, nunca dado da mensagem.
/// </summary>
public sealed class MetricasDaMensageria
{
    public const string Medidor = "Pedidos.Mensageria";

    public const string MensagensPendentes = "outbox.mensagens_pendentes";
    public const string TentativasDeRetry = "mensageria.tentativas_de_retry";
    public const string MensagensNaDlq = "mensageria.mensagens_na_dlq";

    public const string Motivo = "motivo";

    private const long SemContagem = -1;

    private readonly Counter<long> _retry;
    private readonly Counter<long> _dlq;

    // Só quem publica o outbox conta as pendentes. Até a primeira contagem o gauge não mede nada, em vez
    // de dizer zero: o worker, que não publica, não informa um outbox vazio.
    private long _pendentes = SemContagem;

    public MetricasDaMensageria(IMeterFactory medidores)
    {
        var medidor = medidores.Create(Medidor);

        medidor.CreateObservableGauge(
            MensagensPendentes,
            MedirPendentes,
            "{mensagem}",
            "Mensagens do outbox ainda sem publicar, contadas no começo de cada ciclo do publicador.");
        _retry = medidor.CreateCounter<long>(TentativasDeRetry, "{mensagem}", "Mensagens enviadas a uma fila de retry.");
        _dlq = medidor.CreateCounter<long>(MensagensNaDlq, "{mensagem}", "Mensagens enviadas à DLQ.");
    }

    public void RegistrarPendentes(long quantidade) => Interlocked.Exchange(ref _pendentes, quantidade);

    public void RegistrarRetry(string motivo) => _retry.Add(1, new KeyValuePair<string, object?>(Motivo, motivo));

    public void RegistrarDlq(string motivo) => _dlq.Add(1, new KeyValuePair<string, object?>(Motivo, motivo));

    private IEnumerable<Measurement<long>> MedirPendentes()
    {
        var pendentes = Interlocked.Read(ref _pendentes);
        return pendentes == SemContagem ? [] : [new Measurement<long>(pendentes)];
    }
}
