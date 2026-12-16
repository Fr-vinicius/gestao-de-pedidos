using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.ResumirPedidos;

/// <summary>A contagem de pedidos da conta por status, para os cards da tela.</summary>
public sealed class ResumirPedidosHandler(IContaAtual contaAtual, IConsultaDePedidos consulta)
{
    public async Task<Resultado<ContagemPorStatus>> ExecutarAsync(CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        return Resultado.Ok(await consulta.ContarPorStatusAsync(cancellationToken));
    }
}
