using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class PrecoValidoAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) =>
        valor is decimal preco ? Dinheiro.Criar(preco) : Resultado.Falha(ErrosDeNome.Obrigatorio);
}
