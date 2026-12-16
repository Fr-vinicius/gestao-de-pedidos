using Microsoft.Extensions.Time.Testing;

namespace Pedidos.GoldenTests.Formato;

/// <summary>
/// O relógio falso do worker, que conta as esperas do processamento já começadas. Andar o relógio antes
/// de a espera começar não a encurta, e o pedido ficaria em Processando: o teste espera a espera
/// começar e só então anda os 5 segundos, e as datas do histórico saem sempre as mesmas.
/// </summary>
internal sealed class RelogioDoWorker(DateTimeOffset inicio) : FakeTimeProvider(inicio)
{
    public static readonly TimeSpan EsperaDoProcessamento = TimeSpan.FromSeconds(5);

    private int _esperasComecadas;

    public int EsperasComecadas => Volatile.Read(ref _esperasComecadas);

    // A espera do processamento é um Task.Delay: um temporizador sem repetição. O batimento de saúde
    // também tem 5 segundos, mas se repete.
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (dueTime == EsperaDoProcessamento && period == Timeout.InfiniteTimeSpan)
        {
            Interlocked.Increment(ref _esperasComecadas);
        }

        return base.CreateTimer(callback, state, dueTime, period);
    }
}
