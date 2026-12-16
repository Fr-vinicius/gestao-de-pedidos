using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade;

public interface IEmissorDeTokens
{
    AccessToken EmitirAccessToken(Usuario usuario, DateTimeOffset agora);

    RefreshTokenGerado GerarRefreshToken();

    /// <summary>O hash com que um refresh token é guardado e procurado. O token em si nunca é gravado.</summary>
    string HashDoRefreshToken(string token);
}
