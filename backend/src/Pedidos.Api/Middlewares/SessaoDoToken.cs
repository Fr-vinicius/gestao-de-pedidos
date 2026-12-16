using System.Security.Claims;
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

    private Guid? Ler(string claim) =>
        Guid.TryParse(acessor.HttpContext?.User.FindFirstValue(claim), out var valor) ? valor : null;
}
