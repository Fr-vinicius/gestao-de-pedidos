using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Identidade.Suporte;

/// <summary>O que na API sai do token: quem é o usuário da requisição e de que conta.</summary>
internal sealed class SessaoFalsa : IUsuarioAtual, IContaAtual
{
    public UsuarioId? UsuarioId { get; set; }

    public ContaId? ContaId { get; set; }
}
