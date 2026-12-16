using Pedidos.Application.Pedidos.CriarPedido;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Pedidos;

public sealed class FormaDoProdutoValidaAttribute : FormaDeInformarValidaAttribute
{
    protected override Resultado Conferir(CriarPedidoRequest requisicao) =>
        FormaDeInformar.Produto(requisicao.Produto, requisicao.ProdutoId);
}
