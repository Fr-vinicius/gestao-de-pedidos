using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Identidade;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// A conta e o usuário da requisição, lidos das claims do access token já validado. Requisição
/// anônima não tem nenhum dos dois.
/// </summary>
internal sealed class SessaoDoToken(IHttpContextAccessor acessor) : IContaAtual, IUsuarioAtual
{
    public ContaId? ContaId => Ler(ClaimsDoAccessToken.Conta) is { } valor ? new ContaId(valor) : null;

    public UsuarioId? UsuarioId => Ler(ClaimsDoAccessToken.Usuario) is { } valor ? new UsuarioId(valor) : null;

    /// <summary>Quando o access token vence (claim exp). O stream de tempo real termina nesse momento.</summary>
    public DateTimeOffset? ExpiraEm =>
        long.TryParse(acessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Exp), out var segundos)
            ? DateTimeOffset.FromUnixTimeSeconds(segundos)
            : null;

    private Guid? Ler(string claim) =>
        Guid.TryParse(acessor.HttpContext?.User.FindFirstValue(claim), out var valor) ? valor : null;
}
