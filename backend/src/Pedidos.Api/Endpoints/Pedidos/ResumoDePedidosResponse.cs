using Pedidos.Application.Pedidos;

namespace Pedidos.Api.Endpoints.Pedidos;

// Sempre os três status, com zero quando a conta não tem pedido naquele status.
public sealed record ResumoDePedidosResponse(int Pendente, int Processando, int Finalizado)
{
    public static ResumoDePedidosResponse De(ContagemPorStatus contagem) =>
        new(contagem.Pendente, contagem.Processando, contagem.Finalizado);
}
