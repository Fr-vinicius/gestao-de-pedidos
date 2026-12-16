using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class TamanhoDePaginaValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => Paginacao.ValidarTamanho(valor as int?);
}
