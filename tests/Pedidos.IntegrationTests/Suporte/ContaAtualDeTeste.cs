using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>A conta da sessão, escolhida pelo teste. Nulo é uma sessão sem conta.</summary>
internal sealed class ContaAtualDeTeste(ContaId? contaId) : IContaAtual
{
    public ContaId? ContaId { get; } = contaId;
}
