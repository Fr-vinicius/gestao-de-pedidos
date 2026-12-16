using Pedidos.Application.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade;

/// <summary>
/// Abre uma sessão nova para o usuário: um access token e o primeiro refresh token de uma família.
/// O cadastro e o login abrem sessão do mesmo jeito. Quem chama confirma a gravação.
/// </summary>
public sealed class AberturaDeSessao(IEmissorDeTokens emissor, IRefreshTokenRepository refreshTokens, IGeradorDeId ids)
{
    public Sessao Abrir(Usuario usuario, DateTimeOffset agora)
    {
        var gerado = emissor.GerarRefreshToken();
        var refreshToken = RefreshToken.Emitir(ids.Novo(), usuario.Id, familiaId: ids.Novo(), gerado.Hash, agora);
        refreshTokens.Adicionar(refreshToken);

        var accessToken = emissor.EmitirAccessToken(usuario, agora);

        return new Sessao(accessToken.Valor, accessToken.ExpiraEm, gerado.Valor, refreshToken.ExpiraEm);
    }
}
