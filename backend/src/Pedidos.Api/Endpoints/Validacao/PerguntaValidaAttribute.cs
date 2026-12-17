using Pedidos.Application.Analises.ResponderPergunta;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints.Validacao;

public sealed class PerguntaValidaAttribute : RegraDoDominioAttribute
{
    protected override Resultado Conferir(object? valor) => TextoDaPergunta.Validar(valor as string);
}
