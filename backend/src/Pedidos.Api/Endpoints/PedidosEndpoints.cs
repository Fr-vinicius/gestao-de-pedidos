using Pedidos.Api.Endpoints.Listas;
using Pedidos.Api.Endpoints.Pedidos;
using Pedidos.Api.Endpoints.Validacao;
using Pedidos.Api.Middlewares;
using Pedidos.Api.TempoReal;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos.CriarPedido;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Application.Pedidos.ObterPedido;
using Pedidos.Application.Pedidos.ResumirPedidos;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints;

public static class PedidosEndpoints
{
    public const string Rota = "/orders";

    public static IEndpointRouteBuilder MapPedidos(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup(Rota).WithTags("Pedidos");

        grupo.MapPost(string.Empty, CriarAsync)
            .ComIdempotencia<CriarPedidoRequest, PedidoResponse>()
            .Produces<PedidoResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        grupo.MapGet(string.Empty, ListarAsync)
            .Produces<PedidoResponse[]>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapGet("/summary", ResumirAsync)
            .Produces<ResumoDePedidosResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapGet("/stream", Acompanhar)
            .RequireRateLimiting(LimitesDeRequisicao.TempoReal)
            .Produces(StatusCodes.Status200OK, contentType: StreamDeStatus.TipoDeConteudo)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        grupo.MapGet("/{id:guid}", ObterAsync)
            .Produces<PedidoDetalhadoResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return rotas;
    }

    private static async Task<IResult> CriarAsync(
        CriarPedidoRequest requisicao,
        CriarPedidoHandler handler,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new CriarPedidoComando(
                requisicao.Cliente,
                requisicao.ClienteId,
                requisicao.Produto,
                requisicao.ProdutoId,
                requisicao.Valor),
            cancellationToken);

        return resultado.ParaResposta(pedido => TypedResults.Created($"{Rota}/{pedido.Id}", PedidoResponse.De(pedido)));
    }

    private static async Task<IResult> ListarAsync(
        [StatusDoPedidoValido] string? status,
        string? busca,
        [OrdemDePedidosValida] string? ordem,
        [PaginaValida] int? pagina,
        [TamanhoDePaginaValido] int? tamanho,
        ListarPedidosHandler handler,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new ListarPedidosFiltro(status, busca, ordem, pagina, tamanho),
            cancellationToken);

        return resultado.ParaResposta(pedidos => pedidos.ParaResposta(http.Response, PedidoResponse.De));
    }

    private static async Task<IResult> ResumirAsync(ResumirPedidosHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(cancellationToken);

        return resultado.ParaResposta(contagem => TypedResults.Ok(ResumoDePedidosResponse.De(contagem)));
    }

    // A conta e o prazo saem só do token: o stream recebe os avisos dessa conta até o token vencer.
    private static IResult Acompanhar(SessaoDoToken sessao, DistribuidorDeStatus distribuidor) =>
        sessao.ContaId is { } conta && sessao.ExpiraEm is { } expiraEm
            ? new StreamDeStatus(distribuidor, conta, expiraEm)
            : ErrosDeSessao.Invalida.ParaProblema();

    private static async Task<IResult> ObterAsync(Guid id, ObterPedidoHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(new PedidoId(id), cancellationToken);

        return resultado.ParaResposta(pedido => TypedResults.Ok(PedidoDetalhadoResponse.De(pedido)));
    }
}
