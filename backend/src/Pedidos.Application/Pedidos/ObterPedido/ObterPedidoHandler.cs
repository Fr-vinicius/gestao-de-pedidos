using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos.ObterPedido;

public sealed class ObterPedidoHandler(IContaAtual contaAtual, IConsultaDePedidos consulta)
{
    public async Task<Resultado<PedidoComHistorico>> ExecutarAsync(PedidoId id, CancellationToken cancellationToken)
    {
        if (contaAtual.ContaId is null)
        {
            return ErrosDeSessao.Invalida;
        }

        // Pedido de outra conta não aparece na consulta: a resposta é a mesma de um id que não existe.
        var pedido = await consulta.ObterAsync(id, cancellationToken);

        return pedido is null ? ErrosDePedido.NaoEncontrado : Resultado.Ok(pedido);
    }
}
