using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia;

/// <summary>
/// Quem aplica migrations não tem sessão. Sem conta, os filtros e o RLS não devolvem nenhuma linha de
/// negócio, que é o que se espera de quem só mexe na estrutura.
/// </summary>
internal sealed class SemConta : IContaAtual
{
    public ContaId? ContaId => null;
}
