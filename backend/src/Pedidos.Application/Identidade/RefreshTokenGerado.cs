namespace Pedidos.Application.Identidade;

/// <summary>Refresh token recém-gerado: o valor vai para o navegador, e só o hash vai para o banco.</summary>
public sealed record RefreshTokenGerado(string Valor, string Hash);
