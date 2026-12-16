using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class OrdemDePedidosValidaAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => OrdemDePedidos.Criar(valor as string);
}
