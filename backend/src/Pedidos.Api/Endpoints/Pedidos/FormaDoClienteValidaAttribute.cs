using Pedidos.Application.Pedidos.CriarPedido;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Pedidos;

public sealed class FormaDoClienteValidaAttribute : FormaDeInformarValidaAttribute
{
    protected override Resultado Conferir(CriarPedidoRequest requisicao) =>
        FormaDeInformar.Cliente(requisicao.Cliente, requisicao.ClienteId);
}
