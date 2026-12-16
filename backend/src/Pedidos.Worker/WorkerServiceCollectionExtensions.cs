using Pedidos.Infrastructure;

namespace Pedidos.Worker;

public static class WorkerServiceCollectionExtensions
{
    /// <summary>O worker inteiro: o processamento de pedidos, que vem da infraestrutura, e o batimento de saúde.</summary>
    public static IServiceCollection AddWorker(
        this IServiceCollection services,
        IConfiguration configuracao,
        ArquivoDeBatimento batimento) =>
        services
            .AddProcessamentoDePedidos(configuracao)
            .AddSingleton(batimento)
            .AddHostedService<BatimentoDeSaude>();
}
