using Pedidos.Application.Identidade;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Application.Tests.Identidade.Suporte;

internal sealed class UsuariosEmMemoria : IUsuarioRepository
{
    public List<Usuario> Itens { get; } = [];

    /// <summary>Os e-mails travados, na ordem. Em memória não há concorrência: quem prova a fila é a integração.</summary>
    public List<Email> EmailsTravados { get; } = [];

    public Task TravarEmailAsync(Email email, CancellationToken cancellationToken)
    {
        EmailsTravados.Add(email);
        return Task.CompletedTask;
    }

    public Task<Usuario?> ObterPorIdAsync(UsuarioId id, CancellationToken cancellationToken) =>
        Task.FromResult(Itens.SingleOrDefault(usuario => usuario.Id == id));

    public Task<Usuario?> ObterPorEmailAsync(Email email, CancellationToken cancellationToken) =>
        Task.FromResult(Itens.SingleOrDefault(usuario => usuario.Email == email));

    public Task<bool> ExisteComEmailAsync(Email email, CancellationToken cancellationToken) =>
        Task.FromResult(Itens.Any(usuario => usuario.Email == email));

    public void Adicionar(Usuario usuario) => Itens.Add(usuario);
}
