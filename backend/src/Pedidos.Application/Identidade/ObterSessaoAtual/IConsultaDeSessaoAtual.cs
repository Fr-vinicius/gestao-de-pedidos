using Pedidos.Domain.Comum;

namespace Pedidos.Application.Identidade.ObterSessaoAtual;

/// <summary>Leitura direta, sem passar pelos agregados: a sessão atual só é exibida.</summary>
public interface IConsultaDeSessaoAtual
{
    Task<SessaoAtual?> ObterAsync(UsuarioId usuarioId, ContaId contaId, CancellationToken cancellationToken);
}
