using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class NomeValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(string? valor) => TextoDeNome.Validar(valor);
}
