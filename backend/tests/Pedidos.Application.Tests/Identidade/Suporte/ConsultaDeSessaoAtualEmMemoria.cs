using Pedidos.Application.Identidade.ObterSessaoAtual;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Tests.Identidade.Suporte;

internal sealed class ConsultaDeSessaoAtualEmMemoria(UsuariosEmMemoria usuarios, ContasEmMemoria contas)
    : IConsultaDeSessaoAtual
{
    public Task<SessaoAtual?> ObterAsync(UsuarioId usuarioId, ContaId contaId, CancellationToken cancellationToken)
    {
        var sessao =
            from usuario in usuarios.Itens
            join conta in contas.Itens on usuario.ContaId equals conta.Id
            where usuario.Id == usuarioId && usuario.ContaId == contaId
            select new SessaoAtual(usuario.Id, usuario.Nome, usuario.Email, conta.Id, conta.Nome);

        return Task.FromResult(sessao.SingleOrDefault());
    }
}
