using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class OrdemDeClientesValidaAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => OrdemDeClientes.Criar(valor as string);
}
