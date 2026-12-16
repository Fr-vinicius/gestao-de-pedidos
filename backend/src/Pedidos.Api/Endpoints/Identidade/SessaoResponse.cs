using Pedidos.Application.Identidade;

namespace Pedidos.Api.Endpoints.Identidade;

/// <summary>O refresh token não aparece aqui: vai só no cookie, fora do alcance do JavaScript.</summary>
public sealed record SessaoResponse(string AccessToken, DateTimeOffset ExpiraEm)
{
    public static SessaoResponse De(Sessao sessao) =>
        new(sessao.AccessToken, sessao.AccessTokenExpiraEm);
}
