using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

/// <summary>Para nome que pode faltar: sem o campo não há o que conferir, e com ele vale a regra de todo nome.</summary>
public sealed class NomeOpcionalValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) =>
        valor is null ? Resultado.Ok() : TextoDeNome.Validar(valor as string);
}
