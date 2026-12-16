using Pedidos.Domain.Comum;
using Pedidos.Domain.Identidade;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class SenhaValidaAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => Senha.Criar(valor as string);
}
