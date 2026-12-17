using Pedidos.Application.Comum;

namespace Pedidos.Application.Tests.Suporte;

/// <summary>
/// Conta as gravações: zero quer dizer que o caso de uso desistiu sem gravar nada. Grava e confirma de
/// uma vez, como sem idempotência; com a confirmação adiada, como na idempotência, só confirma em
/// <see cref="Confirmar"/>.
/// </summary>
internal sealed class UnidadeDeTrabalhoFalsa : IUnidadeDeTrabalho
{
    private readonly List<Action> _depoisDeConfirmar = [];

    public int Gravacoes { get; private set; }

    public bool ConfirmacaoAdiada { get; set; }

    public void Zerar() => Gravacoes = 0;

    public Task SalvarAsync(CancellationToken cancellationToken)
    {
        Gravacoes++;

        if (!ConfirmacaoAdiada)
        {
            Confirmar();
        }

        return Task.CompletedTask;
    }

    public void DepoisDeConfirmar(Action acao) => _depoisDeConfirmar.Add(acao);

    public void Confirmar()
    {
        foreach (var acao in _depoisDeConfirmar)
        {
            acao();
        }

        _depoisDeConfirmar.Clear();
    }

    public void Desfazer() => _depoisDeConfirmar.Clear();
}
