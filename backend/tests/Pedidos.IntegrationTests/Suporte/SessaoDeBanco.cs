using Microsoft.Extensions.DependencyInjection;
using Pedidos.Infrastructure.Persistencia;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Um escopo como o de uma requisição: uma conta e um contexto, montados pelo mesmo registro que a
/// API e o worker usam.
/// </summary>
public sealed class SessaoDeBanco : IAsyncDisposable
{
    private readonly ServiceProvider _provedor;
    private readonly AsyncServiceScope _escopo;

    internal SessaoDeBanco(ServiceProvider provedor)
    {
        _provedor = provedor;
        _escopo = provedor.CreateAsyncScope();
        Contexto = _escopo.ServiceProvider.GetRequiredService<PedidosDbContext>();
    }

    public PedidosDbContext Contexto { get; }

    /// <summary>Uma porta da aplicação, com a implementação de verdade, no mesmo escopo do contexto.</summary>
    public T Porta<T>()
        where T : notnull => _escopo.ServiceProvider.GetRequiredService<T>();

    public async ValueTask DisposeAsync()
    {
        await _escopo.DisposeAsync();
        await _provedor.DisposeAsync();
    }
}
