using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

namespace Pedidos.Application.Tests.Suporte;

/// <summary>Ouve, em memória, os instrumentos criados por uma fábrica de medidores, e guarda cada medida.</summary>
internal sealed class MedicoesCapturadas : IDisposable
{
    private readonly MeterListener _ouvinte = new();
    private readonly ConcurrentQueue<Medicao> _medicoes = new();

    public MedicoesCapturadas(IMeterFactory fabrica)
    {
        _ouvinte.InstrumentPublished = (instrumento, ouvinte) =>
        {
            if (ReferenceEquals(instrumento.Meter.Scope, fabrica))
            {
                ouvinte.EnableMeasurementEvents(instrumento);
            }
        };
        _ouvinte.SetMeasurementEventCallback<long>((instrumento, valor, atributos, _) => Guardar(instrumento, valor, atributos));
        _ouvinte.SetMeasurementEventCallback<double>((instrumento, valor, atributos, _) => Guardar(instrumento, valor, atributos));
        _ouvinte.Start();
    }

    public IReadOnlyList<Medicao> De(string instrumento) => [.. _medicoes.Where(medicao => medicao.Instrumento == instrumento)];

    public void Dispose() => _ouvinte.Dispose();

    private void Guardar(Instrument instrumento, double valor, ReadOnlySpan<KeyValuePair<string, object?>> atributos) =>
        _medicoes.Enqueue(new Medicao(instrumento.Name, valor, new Dictionary<string, object?>(atributos.ToArray())));
}
