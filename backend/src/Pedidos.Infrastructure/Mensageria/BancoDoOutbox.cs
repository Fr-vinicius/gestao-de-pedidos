using Npgsql;
using Pedidos.Infrastructure.Observabilidade;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// O acesso do publicador ao banco, com o usuário pedidos_outbox, que só enxerga a tabela do outbox.
/// Fica fora do EF Core: o publicador lê todas as contas por definição e não passa pelo isolamento por conta.
/// </summary>
public sealed class BancoDoOutbox(string connectionString) : IAsyncDisposable
{
    private readonly NpgsqlDataSource _fonte = new NpgsqlDataSourceBuilder(connectionString)
        .ConfigureTracing(RastreamentoDoBanco.Configurar)
        .Build();

    internal Task<LoteDoOutbox> ReservarLoteAsync(int tamanho, CancellationToken cancellationToken) =>
        LoteDoOutbox.ReservarAsync(_fonte, tamanho, cancellationToken);

    public ValueTask DisposeAsync() => _fonte.DisposeAsync();
}
