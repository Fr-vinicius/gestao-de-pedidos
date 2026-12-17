using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia;

internal sealed class UnidadeDeTrabalho(PedidosDbContext contexto, TransacaoAtual transacao) : IUnidadeDeTrabalho
{
    public async Task SalvarAsync(CancellationToken cancellationToken)
    {
        await contexto.SaveChangesAsync(cancellationToken);

        // Quem pediu uma trava abriu uma transação: a gravação só vale, e a trava só é solta, no commit.
        // Com a transação reservada pela idempotência, o commit fica para quem reservou.
        await transacao.ConfirmarSeNaoReservadaAsync(cancellationToken);
    }

    public void DepoisDeConfirmar(Action acao) => transacao.DepoisDeConfirmar(acao);
}
