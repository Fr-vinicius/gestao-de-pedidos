using Microsoft.Extensions.Options;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// Para rota que se autentica por cookie. O navegador envia o cookie sozinho, também quando a
/// requisição parte de outro site, então a rota só segue se o header Origin for de uma origem
/// conhecida. Sem o header a requisição é recusada: todo navegador atual o envia em POST.
/// </summary>
internal sealed class ConferenciaDeOrigem(IOptions<OpcoesDeSessao> opcoes) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var origem = context.HttpContext.Request.Headers.Origin.ToString();

        return opcoes.Value.OrigensPermitidas.Contains(origem, StringComparer.OrdinalIgnoreCase)
            ? await next(context)
            : ErrosDeOrigem.NaoPermitida.ParaProblema();
    }
}
