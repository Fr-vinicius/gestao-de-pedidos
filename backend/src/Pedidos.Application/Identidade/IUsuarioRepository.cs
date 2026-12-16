using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Identidade;

public interface IUsuarioRepository
{
    /// <summary>
    /// Põe em fila quem disputa o mesmo e-mail (cadastro e login). O seguinte só passa quando a unidade
    /// de trabalho de quem chegou antes termina, e então já lê o que foi gravado. Chamar antes de ler.
    /// </summary>
    Task TravarEmailAsync(Email email, CancellationToken cancellationToken);

    Task<Usuario?> ObterPorIdAsync(UsuarioId id, CancellationToken cancellationToken);

    Task<Usuario?> ObterPorEmailAsync(Email email, CancellationToken cancellationToken);

    Task<bool> ExisteComEmailAsync(Email email, CancellationToken cancellationToken);

    void Adicionar(Usuario usuario);
}
