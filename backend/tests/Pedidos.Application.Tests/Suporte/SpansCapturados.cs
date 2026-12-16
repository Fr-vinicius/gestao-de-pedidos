using System.Collections.Concurrent;
using System.Diagnostics;

namespace Pedidos.Application.Tests.Suporte;

/// <summary>
/// Ouve, em memória, os spans das fontes pedidas e guarda os que terminaram. As fontes são as mesmas
/// para todos os testes: quem consulta filtra pelo trace do próprio teste.
/// </summary>
internal sealed class SpansCapturados : IDisposable
{
    private readonly ActivityListener _ouvinte;
    private readonly ConcurrentQueue<Activity> _terminados = new();

    public SpansCapturados(params string[] fontes)
    {
        _ouvinte = new ActivityListener
        {
            ShouldListenTo = origem => fontes.Contains(origem.Name),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = _terminados.Enqueue,
        };
        ActivitySource.AddActivityListener(_ouvinte);
    }

    public IReadOnlyList<Activity> DoTrace(ActivityTraceId trace) => [.. _terminados.Where(span => span.TraceId == trace)];

    public void Dispose() => _ouvinte.Dispose();
}
