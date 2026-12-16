namespace Pedidos.IntegrationTests.Suporte;

/// <summary>O que o navegador teria depois de entrar: o access token em memória e o refresh token no cookie.</summary>
internal sealed record SessaoAberta(string Email, string AccessToken, string RefreshToken);
