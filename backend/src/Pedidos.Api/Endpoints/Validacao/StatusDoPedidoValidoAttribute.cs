using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class StatusDoPedidoValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => FiltroDePedidos.ValidarStatus(valor as string);
}
