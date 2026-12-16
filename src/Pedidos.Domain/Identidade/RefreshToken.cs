using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

/// <summary>
/// Token de renovação de sessão. Guarda só o hash. Cada token vale para um uso: ao renovar, nasce
/// outro da mesma família. Um token já usado que reaparece indica roubo, e a família inteira cai.
/// </summary>
public sealed class RefreshToken : Entidade<Guid>
{
    public static readonly TimeSpan Validade = TimeSpan.FromDays(7);

    private RefreshToken(
        Guid id,
        UsuarioId usuarioId,
        Guid familiaId,
        string tokenHash,
        DateTimeOffset criadoEm)
        : base(id)
    {
        UsuarioId = usuarioId;
        FamiliaId = familiaId;
        TokenHash = tokenHash;
        CriadoEm = criadoEm;
        ExpiraEm = criadoEm + Validade;
    }

    public UsuarioId UsuarioId { get; }

    public Guid FamiliaId { get; }

    public string TokenHash { get; }

    public DateTimeOffset CriadoEm { get; }

    public DateTimeOffset ExpiraEm { get; }

    public DateTimeOffset? UsadoEm { get; private set; }

    public DateTimeOffset? RevogadoEm { get; private set; }

    public bool JaFoiUsado => UsadoEm is not null;

    /// <summary>Primeiro token de uma sessão: abre uma família nova.</summary>
    public static RefreshToken Emitir(Guid id, UsuarioId usuarioId, Guid familiaId, string tokenHash, DateTimeOffset agora) =>
        new(id, usuarioId, familiaId, tokenHash, agora);

    public bool EstaAtivo(DateTimeOffset agora) =>
        UsadoEm is null && RevogadoEm is null && agora < ExpiraEm;

    /// <summary>Marca o uso e devolve o sucessor, na mesma família.</summary>
    public Resultado<RefreshToken> Renovar(Guid novoId, string novoTokenHash, DateTimeOffset agora)
    {
        if (!EstaAtivo(agora))
        {
            return ErrosDeRefreshToken.Inativo;
        }

        UsadoEm = agora;
        return Resultado.Ok(new RefreshToken(novoId, UsuarioId, FamiliaId, novoTokenHash, agora));
    }

    /// <summary>Revogar duas vezes mantém a data da primeira.</summary>
    public void Revogar(DateTimeOffset agora) => RevogadoEm ??= agora;
}
