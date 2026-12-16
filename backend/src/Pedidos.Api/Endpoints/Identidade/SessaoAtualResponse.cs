using Pedidos.Application.Identidade.ObterSessaoAtual;

namespace Pedidos.Api.Endpoints.Identidade;

public sealed record SessaoAtualResponse(UsuarioDaSessaoResponse Usuario, ContaDaSessaoResponse Conta)
{
    public static SessaoAtualResponse De(SessaoAtual sessao) => new(
        new UsuarioDaSessaoResponse(sessao.UsuarioId.Valor, sessao.UsuarioNome, sessao.UsuarioEmail.Endereco),
        new ContaDaSessaoResponse(sessao.ContaId.Valor, sessao.ContaNome));
}
