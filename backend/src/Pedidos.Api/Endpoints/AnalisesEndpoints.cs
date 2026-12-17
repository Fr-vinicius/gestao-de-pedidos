using Pedidos.Api.Endpoints.Analises;
using Pedidos.Api.Middlewares;
using Pedidos.Application.Analises.ObterStatusDasPerguntas;
using Pedidos.Application.Analises.ResponderPergunta;

namespace Pedidos.Api.Endpoints;

public static class AnalisesEndpoints
{
    public const string Rota = "/analytics";

    public static IEndpointRouteBuilder MapAnalises(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup(Rota).WithTags("Análises");

        grupo.MapPost("/ask", PerguntarAsync)
            .RequireRateLimiting(LimitesDeRequisicao.Perguntas)
            .Produces<RespostaDaPerguntaResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        grupo.MapGet("/ask/status", ObterStatus)
            .Produces<StatusDasPerguntasResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return rotas;
    }

    private static IResult ObterStatus(ObterStatusDasPerguntasHandler handler) =>
        handler.Executar().ParaResposta(status => TypedResults.Ok(StatusDasPerguntasResponse.De(status)));

    private static async Task<IResult> PerguntarAsync(
        PerguntaRequest requisicao,
        ResponderPerguntaHandler handler,
        TimeProvider relogio,
        ILoggerFactory logs,
        CancellationToken cancellationToken)
    {
        var inicio = relogio.GetTimestamp();
        var resultado = await handler.ExecutarAsync(new ResponderPerguntaComando(requisicao.Pergunta), cancellationToken);
        var milissegundos = relogio.GetElapsedTime(inicio).TotalMilliseconds;

        var logger = logs.CreateLogger(typeof(AnalisesEndpoints));
        if (resultado.Falhou)
        {
            logger.PerguntaSemResposta(milissegundos, resultado.Erro.Codigo);
        }

        return resultado.ParaResposta(resposta =>
        {
            logger.PerguntaRespondida(
                milissegundos,
                resposta.Voltas,
                string.Join(", ", resposta.Consultas.Select(consulta => consulta.Ferramenta)),
                resposta.Uso.Entrada,
                resposta.Uso.Saida);

            return TypedResults.Ok(RespostaDaPerguntaResponse.De(resposta));
        });
    }
}
