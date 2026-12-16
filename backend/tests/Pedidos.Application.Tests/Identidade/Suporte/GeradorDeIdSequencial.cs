using Pedidos.Application.Comum;

namespace Pedidos.Application.Tests.Identidade.Suporte;

internal sealed class GeradorDeIdSequencial : IGeradorDeId
{
    private int _proximo;

    public Guid Novo() => Guid.Parse($"0193f6a0-0000-7000-8000-{++_proximo:D12}");
}
