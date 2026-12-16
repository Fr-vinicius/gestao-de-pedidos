using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

/// <summary>Para o preço do produto e o valor do pedido: os dois seguem a regra de todo valor em dinheiro.</summary>
public sealed class DinheiroValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) =>
        valor is decimal dinheiro ? Dinheiro.Criar(dinheiro) : Resultado.Falha(ErrosDeNome.Obrigatorio);
}
