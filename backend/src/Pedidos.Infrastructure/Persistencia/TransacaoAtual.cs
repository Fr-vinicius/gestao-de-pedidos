namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// A transação da requisição, e quem a confirma. O normal é a unidade de trabalho confirmar ao gravar.
/// Quando alguém a reserva (a idempotência), a unidade de trabalho só grava e quem reservou confirma no
/// fim: é o que põe na mesma transação a chave, o que o caso de uso gravou e a resposta guardada.
/// </summary>
internal sealed class TransacaoAtual(PedidosDbContext contexto)
{
    private bool _reservada;

    /// <summary>Sem gravação confirmada, a transação é desfeita quando a requisição termina.</summary>
    public async Task AbrirAsync(CancellationToken cancellationToken)
    {
        if (contexto.Database.CurrentTransaction is null)
        {
            await contexto.Database.BeginTransactionAsync(cancellationToken);
        }
    }

    /// <summary>Quem reserva fica com a confirmação: termina com Confirmar ou com Desfazer.</summary>
    public async Task ReservarAsync(CancellationToken cancellationToken)
    {
        await AbrirAsync(cancellationToken);
        _reservada = true;
    }

    /// <summary>A confirmação da unidade de trabalho: não faz nada enquanto a transação está reservada.</summary>
    public Task ConfirmarSeNaoReservadaAsync(CancellationToken cancellationToken) =>
        _reservada ? Task.CompletedTask : ConfirmarAsync(cancellationToken);

    public async Task ConfirmarAsync(CancellationToken cancellationToken)
    {
        if (contexto.Database.CurrentTransaction is { } transacao)
        {
            await transacao.CommitAsync(cancellationToken);
            await transacao.DisposeAsync();
        }

        _reservada = false;
    }

    public async Task DesfazerAsync(CancellationToken cancellationToken)
    {
        if (contexto.Database.CurrentTransaction is { } transacao)
        {
            await transacao.RollbackAsync(cancellationToken);
            await transacao.DisposeAsync();
        }

        _reservada = false;
    }
}
