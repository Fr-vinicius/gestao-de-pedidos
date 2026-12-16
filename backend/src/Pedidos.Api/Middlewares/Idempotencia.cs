using System.Net.Mime;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// Para POST que cria. Com a mesma Idempotency-Key, a mesma requisição é atendida uma vez só: o
/// reenvio recebe a resposta guardada (status, corpo e Location), sem rodar o caso de uso de novo. Só
/// resposta de sucesso é guardada. Qualquer outra desfaz o que a requisição gravou e deixa a chave livre.
/// </summary>
internal sealed class Idempotencia<TRequisicao, TResposta>(IRegistroDeIdempotencia registro, IOptions<JsonOptions> json)
    : IEndpointFilter
{
    private readonly JsonSerializerOptions _formatoDaApi = json.Value.SerializerOptions;

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var cancelamento = http.RequestAborted;

        var chave = LerChave(http.Request);
        if (chave.Falhou)
        {
            return chave.Erro.ParaProblema();
        }

        var requisicao = context.Arguments.OfType<TRequisicao>().Single();
        var reserva = await registro.ReservarAsync(chave.Valor, RotaDe(http), HashDe(requisicao), cancelamento);
        if (reserva.Falhou)
        {
            return reserva.Erro.ParaProblema();
        }

        if (reserva.Valor.RespostaGuardada is { } guardada)
        {
            http.Response.Headers[CabecalhosDeIdempotencia.Repetida] = "true";
            if (guardada.Location is { } location)
            {
                http.Response.Headers.Location = location;
            }

            return TypedResults.Text(guardada.Corpo, MediaTypeNames.Application.Json, Encoding.UTF8, guardada.Status);
        }

        var resultado = await next(context);

        if (resultado is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 and var status })
        {
            var corpo = JsonSerializer.Serialize((resultado as IValueHttpResult)?.Value, _formatoDaApi);
            var location = (resultado as Created<TResposta>)?.Location;
            await registro.GuardarRespostaAsync(new RespostaGuardada(status, corpo, location), cancelamento);
        }
        else
        {
            await registro.LiberarAsync(cancelamento);
        }

        return resultado;
    }

    private static Resultado<Guid> LerChave(HttpRequest requisicao)
    {
        var valor = requisicao.Headers[CabecalhosDeIdempotencia.Chave].ToString();
        if (valor.Length == 0)
        {
            return ErrosDeIdempotencia.ChaveObrigatoria;
        }

        return Guid.TryParse(valor, out var chave) ? Resultado.Ok(chave) : ErrosDeIdempotencia.ChaveInvalida;
    }

    // O método e o padrão da rota, e não o endereço digitado: "/customers" e "/Customers/" são a mesma rota.
    private static string RotaDe(HttpContext http) =>
        $"{http.Request.Method} {(http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText?.TrimEnd('/')}";

    // O hash é do corpo já lido, escrito de volta no formato da API: espaço em branco e ordem dos
    // campos não fazem duas requisições iguais parecerem diferentes.
    private string HashDe(TRequisicao requisicao) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(requisicao, _formatoDaApi)));
}
