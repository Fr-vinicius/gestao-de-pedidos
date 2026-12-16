using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class ObrigatorioAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) =>
        string.IsNullOrEmpty(valor as string) ? Resultado.Falha(ErrosDeNome.Obrigatorio) : Resultado.Ok();
}
