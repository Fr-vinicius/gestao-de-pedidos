using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

/// <summary>O usuário da sessão em andamento. Como a conta, sai só do token. Fora de uma sessão não há usuário.</summary>
public interface IUsuarioAtual
{
    UsuarioId? UsuarioId { get; }
}
