using Pedidos.Application.Identidade;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Tests.Identidade.Suporte;

internal sealed class RefreshTokensEmMemoria : IRefreshTokenRepository
{
    public List<RefreshToken> Itens { get; } = [];

    /// <summary>As sessões (famílias) travadas, na ordem.</summary>
    public List<Guid> SessoesTravadas { get; } = [];

    public Task TravarSessaoAsync(Guid familiaId, CancellationToken cancellationToken)
    {
        SessoesTravadas.Add(familiaId);
        return Task.CompletedTask;
    }

    public Task<Guid?> ObterFamiliaAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Itens.SingleOrDefault(token => token.TokenHash == tokenHash)?.FamiliaId);

    public Task<RefreshToken?> ObterPorHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Itens.SingleOrDefault(token => token.TokenHash == tokenHash));

    public Task<IReadOnlyList<RefreshToken>> ListarDaFamiliaAsync(Guid familiaId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RefreshToken>>(Itens.Where(token => token.FamiliaId == familiaId).ToList());

    public void Adicionar(RefreshToken token) => Itens.Add(token);
}
