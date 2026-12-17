using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class OrdemDeProdutosValidaAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => OrdemDeProdutos.Criar(valor as string);
}
