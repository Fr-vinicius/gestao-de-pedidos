using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade;

public interface IRefreshTokenRepository
{
    /// <summary>A sessão (família) do token, sem carregá-lo: é o que se trava antes de ler o token para decidir.</summary>
    Task<Guid?> ObterFamiliaAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Põe em fila quem mexe na mesma sessão (renovação, reuso e saída). O seguinte só passa quando a
    /// unidade de trabalho de quem chegou antes termina. Chamar antes de ler o token.
    /// </summary>
    Task TravarSessaoAsync(Guid familiaId, CancellationToken cancellationToken);

    Task<RefreshToken?> ObterPorHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Todos os tokens de uma sessão, do primeiro ao mais recente, para revogar a sessão inteira.</summary>
    Task<IReadOnlyList<RefreshToken>> ListarDaFamiliaAsync(Guid familiaId, CancellationToken cancellationToken);

    void Adicionar(RefreshToken token);
}
