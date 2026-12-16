using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Identidade.ObterSessaoAtual;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Consultas;

internal sealed class ConsultaDeSessaoAtual(PedidosDbContext contexto) : IConsultaDeSessaoAtual
{
    public Task<SessaoAtual?> ObterAsync(UsuarioId usuarioId, ContaId contaId, CancellationToken cancellationToken) =>
        (from usuario in contexto.Usuarios.AsNoTracking()
         join conta in contexto.Contas.AsNoTracking() on usuario.ContaId equals conta.Id
         where usuario.Id == usuarioId && usuario.ContaId == contaId
         select new SessaoAtual(usuario.Id, usuario.Nome, usuario.Email, conta.Id, conta.Nome))
        .FirstOrDefaultAsync(cancellationToken);
}
