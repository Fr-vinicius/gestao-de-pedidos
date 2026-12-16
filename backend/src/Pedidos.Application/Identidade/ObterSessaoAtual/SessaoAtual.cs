using Pedidos.Domain.Comum;

namespace Pedidos.Application.Identidade.ObterSessaoAtual;

/// <summary>Quem está na sessão: o usuário e a conta dele.</summary>
public sealed record SessaoAtual(
    UsuarioId UsuarioId,
    string UsuarioNome,
    Email UsuarioEmail,
    ContaId ContaId,
    string ContaNome);
