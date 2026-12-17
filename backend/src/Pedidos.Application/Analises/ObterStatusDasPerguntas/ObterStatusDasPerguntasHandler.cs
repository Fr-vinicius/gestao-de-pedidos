using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.ObterStatusDasPerguntas;

public sealed class ObterStatusDasPerguntasHandler(IContaAtual contaAtual, IModeloDeLinguagem modelo)
{
    public Resultado<StatusDasPerguntas> Executar()
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        return Resultado.Ok(new StatusDasPerguntas(modelo.Ativo));
    }
}
