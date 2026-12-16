using Pedidos.Application.Pedidos.TempoReal;

namespace Pedidos.Api.TempoReal;

public static class TempoRealServiceCollectionExtensions
{
    /// <summary>
    /// O distribuidor das conexões abertas desta instância. É ele que o consumidor da fila da instância
    /// (registrado pela infraestrutura) recebe como porta.
    /// </summary>
    public static IServiceCollection AddTempoReal(this IServiceCollection services)
    {
        services.AddSingleton(new DistribuidorDeStatus(DistribuidorDeStatus.AvisosPorConexao));
        services.AddSingleton<IDistribuidorDeStatus>(provedor => provedor.GetRequiredService<DistribuidorDeStatus>());

        return services;
    }
}
