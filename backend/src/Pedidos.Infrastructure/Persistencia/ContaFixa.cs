using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>A conta de quem grava dados de uma conta conhecida, sem sessão de usuário: o seed de demonstração.</summary>
internal sealed class ContaFixa(ContaId contaId) : IContaAtual
{
    public ContaId? ContaId { get; } = contaId;
}
