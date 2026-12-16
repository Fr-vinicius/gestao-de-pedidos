using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class NomeValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => TextoDeNome.Validar(valor as string);
}
