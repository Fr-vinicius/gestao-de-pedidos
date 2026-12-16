using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class ObrigatorioAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(string? valor) =>
        string.IsNullOrEmpty(valor) ? Resultado.Falha(ErrosDeNome.Obrigatorio) : Resultado.Ok();
}
