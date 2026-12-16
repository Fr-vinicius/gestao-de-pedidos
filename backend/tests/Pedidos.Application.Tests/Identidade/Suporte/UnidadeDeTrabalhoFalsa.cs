using Pedidos.Application.Comum;

namespace Pedidos.Application.Tests.Identidade.Suporte;

/// <summary>Conta as confirmações: zero quer dizer que o caso de uso desistiu sem gravar nada.</summary>
internal sealed class UnidadeDeTrabalhoFalsa : IUnidadeDeTrabalho
{
    public int Gravacoes { get; private set; }

    public void Zerar() => Gravacoes = 0;

    public Task SalvarAsync(CancellationToken cancellationToken)
    {
        Gravacoes++;
        return Task.CompletedTask;
    }
}
