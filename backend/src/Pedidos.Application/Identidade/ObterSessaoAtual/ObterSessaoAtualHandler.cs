using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Identidade.ObterSessaoAtual;

public sealed class ObterSessaoAtualHandler(
    IUsuarioAtual usuarioAtual,
    IContaAtual contaAtual,
    IConsultaDeSessaoAtual consulta)
{
    public async Task<Resultado<SessaoAtual>> ExecutarAsync(CancellationToken cancellationToken)
    {
        if (usuarioAtual.UsuarioId is not { } usuarioId || contaAtual.ContaId is not { } contaId)
        {
            return ErrosDeSessao.Invalida;
        }

        // O token pode sobreviver ao usuário: sem o cadastro, ou com ele em outra conta, a sessão não vale.
        var sessao = await consulta.ObterAsync(usuarioId, contaId, cancellationToken);

        return sessao is null ? ErrosDeSessao.Invalida : Resultado.Ok(sessao);
    }
}
