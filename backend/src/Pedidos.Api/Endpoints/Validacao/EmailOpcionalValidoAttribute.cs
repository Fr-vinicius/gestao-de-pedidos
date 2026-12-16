using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

/// <summary>Para e-mail que pode faltar: sem o campo não há o que conferir, e com ele vale a regra de todo e-mail.</summary>
public sealed class EmailOpcionalValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) =>
        valor is null ? Resultado.Ok() : Email.Criar(valor as string);
}
