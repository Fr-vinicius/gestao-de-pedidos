using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia;

internal sealed class UnidadeDeTrabalho(PedidosDbContext contexto) : IUnidadeDeTrabalho
{
    public async Task SalvarAsync(CancellationToken cancellationToken)
    {
        await contexto.SaveChangesAsync(cancellationToken);

        // Quem pediu uma trava abriu uma transação: a gravação só vale, e a trava só é solta, no commit.
        if (contexto.Database.CurrentTransaction is { } transacao)
        {
            await transacao.CommitAsync(cancellationToken);
            await transacao.DisposeAsync();
        }
    }
}
