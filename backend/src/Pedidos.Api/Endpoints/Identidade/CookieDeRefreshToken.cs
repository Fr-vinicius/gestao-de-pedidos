using Pedidos.Application.Identidade;

namespace Pedidos.Api.Endpoints.Identidade;

/// <summary>
/// O refresh token mora num cookie que o JavaScript não lê (HttpOnly), que só trafega em conexão
/// segura (Secure), que não acompanha requisição vinda de outro site (SameSite=Strict) e que o
/// navegador só envia às rotas de sessão (Path).
/// </summary>
internal static class CookieDeRefreshToken
{
    public const string Nome = "refresh_token";

    // O navegador chega à API pelo prefixo /api do Nginx (ou do proxy do Vite), e é esse o caminho que ele compara.
    public const string Caminho = "/api/auth";

    public static string? Ler(HttpRequest requisicao) => requisicao.Cookies[Nome];

    public static void Gravar(HttpResponse resposta, Sessao sessao) =>
        resposta.Cookies.Append(Nome, sessao.RefreshToken, Opcoes(sessao.RefreshTokenExpiraEm));

    public static void Apagar(HttpResponse resposta) => resposta.Cookies.Delete(Nome, Opcoes(expiraEm: null));

    private static CookieOptions Opcoes(DateTimeOffset? expiraEm) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Caminho,
        Expires = expiraEm,
    };
}
