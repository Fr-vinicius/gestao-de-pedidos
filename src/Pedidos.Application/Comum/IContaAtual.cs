using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

/// <summary>
/// A conta da sessão em andamento. Sai só do token, na API, ou da mensagem, no worker. Fora de uma
/// sessão não há conta, e nenhum dado de negócio é lido ou gravado.
/// </summary>
public interface IContaAtual
{
    ContaId? ContaId { get; }
}
