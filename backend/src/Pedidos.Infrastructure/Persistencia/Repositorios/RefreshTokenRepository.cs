using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class RefreshTokenRepository(PedidosDbContext contexto, TravaPorChave trava) : IRefreshTokenRepository
{
    public Task<Guid?> ObterFamiliaAsync(string tokenHash, CancellationToken cancellationToken) =>
        contexto.RefreshTokens
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => (Guid?)token.FamiliaId)
            .FirstOrDefaultAsync(cancellationToken);

    public Task TravarSessaoAsync(Guid familiaId, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"identidade:sessao:{familiaId:N}", cancellationToken);

    public Task<RefreshToken?> ObterPorHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        contexto.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> ListarDaFamiliaAsync(Guid familiaId, CancellationToken cancellationToken) =>
        await contexto.RefreshTokens
            .Where(token => token.FamiliaId == familiaId)
            .OrderBy(token => token.CriadoEm)
            .ToListAsync(cancellationToken);

    public void Adicionar(RefreshToken token) => contexto.RefreshTokens.Add(token);
}
