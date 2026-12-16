namespace Pedidos.Application.Identidade;

/// <summary>O que uma sessão aberta ou renovada entrega a quem entrou.</summary>
public sealed record Sessao(
    string AccessToken,
    DateTimeOffset AccessTokenExpiraEm,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiraEm);
