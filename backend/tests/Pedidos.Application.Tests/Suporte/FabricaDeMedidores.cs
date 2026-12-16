using System.Diagnostics.Metrics;

namespace Pedidos.Application.Tests.Suporte;

/// <summary>
/// Uma fábrica de medidores só do teste. Os instrumentos dela levam a própria fábrica como escopo, e
/// quem ouve pega só esses: as medidas de outro teste rodando ao mesmo tempo não se misturam.
/// </summary>
internal sealed class FabricaDeMedidores : IMeterFactory
{
    private readonly List<Meter> _medidores = [];

    public Meter Create(MeterOptions options)
    {
        var medidor = new Meter(options.Name, options.Version, options.Tags, scope: this);
        _medidores.Add(medidor);
        return medidor;
    }

    public void Dispose()
    {
        foreach (var medidor in _medidores)
        {
            medidor.Dispose();
        }
    }
}
