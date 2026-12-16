using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Tests.Identidade.Suporte;

/// <summary>Tokens previsíveis e numerados, para o teste dizer qual é qual.</summary>
internal sealed class EmissorDeTokensFalso : IEmissorDeTokens
{
    private int _accessTokens;
    private int _refreshTokens;

    public AccessToken EmitirAccessToken(Usuario usuario, DateTimeOffset agora) =>
        new($"access-{++_accessTokens}-de-{usuario.Id}", agora + AccessToken.Validade);

    public RefreshTokenGerado GerarRefreshToken()
    {
        var valor = $"refresh-{++_refreshTokens}";
        return new RefreshTokenGerado(valor, HashDoRefreshToken(valor));
    }

    public string HashDoRefreshToken(string token) => $"sha256({token})";
}
