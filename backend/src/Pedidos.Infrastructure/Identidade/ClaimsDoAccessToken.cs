namespace Pedidos.Infrastructure.Identidade;

/// <summary>Os nomes das claims do access token, para quem emite e quem lê usarem os mesmos.</summary>
public static class ClaimsDoAccessToken
{
    public const string Usuario = "sub";
    public const string Conta = "conta_id";
    public const string Id = "jti";
}
