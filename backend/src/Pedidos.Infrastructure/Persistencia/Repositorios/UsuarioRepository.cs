using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Identidade;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Infrastructure.Persistencia.Repositorios;

internal sealed class UsuarioRepository(PedidosDbContext contexto, TravaPorChave trava) : IUsuarioRepository
{
    public Task TravarEmailAsync(Email email, CancellationToken cancellationToken) =>
        trava.SegurarAsync($"identidade:email:{email.Endereco}", cancellationToken);

    public Task<Usuario?> ObterPorIdAsync(UsuarioId id, CancellationToken cancellationToken) =>
        contexto.Usuarios.FirstOrDefaultAsync(usuario => usuario.Id == id, cancellationToken);

    public Task<Usuario?> ObterPorEmailAsync(Email email, CancellationToken cancellationToken) =>
        contexto.Usuarios.FirstOrDefaultAsync(usuario => usuario.Email == email, cancellationToken);

    public Task<bool> ExisteComEmailAsync(Email email, CancellationToken cancellationToken) =>
        contexto.Usuarios.AnyAsync(usuario => usuario.Email == email, cancellationToken);

    public void Adicionar(Usuario usuario) => contexto.Usuarios.Add(usuario);
}
