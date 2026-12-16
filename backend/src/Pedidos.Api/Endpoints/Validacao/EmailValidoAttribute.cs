using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class EmailValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => Email.Criar(valor as string);
}
