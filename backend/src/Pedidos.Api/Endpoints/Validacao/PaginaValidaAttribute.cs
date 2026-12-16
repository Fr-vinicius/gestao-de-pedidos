using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class PaginaValidaAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => Paginacao.ValidarPagina(valor as int?);
}
