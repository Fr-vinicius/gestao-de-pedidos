namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// A transação da requisição, e quem a confirma. O normal é a unidade de trabalho confirmar ao gravar.
/// Quando alguém a reserva (a idempotência), a unidade de trabalho só grava e quem reservou confirma no
/// fim: é o que põe na mesma transação a chave, o que o caso de uso gravou e a resposta guardada.
/// </summary>
internal sealed class TransacaoAtual(PedidosDbContext contexto)
{
    private readonly List<Action> _depoisDeConfirmar = [];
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

    /// <summary>
    /// Fica guardado até o commit. Com a transação reservada, o caso de uso termina antes de a gravação
    /// valer: o que ele conta ali seria contado de novo no reenvio de uma requisição que caiu antes do commit.
    /// </summary>
    public void DepoisDeConfirmar(Action acao) => _depoisDeConfirmar.Add(acao);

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

        Action[] confirmadas = [.. _depoisDeConfirmar];
        _depoisDeConfirmar.Clear();
        foreach (var acao in confirmadas)
        {
            acao();
        }
    }

    public async Task DesfazerAsync(CancellationToken cancellationToken)
    {
        _depoisDeConfirmar.Clear();

        if (contexto.Database.CurrentTransaction is { } transacao)
        {
            await transacao.RollbackAsync(cancellationToken);
            await transacao.DisposeAsync();
        }

        _reservada = false;
    }
}
