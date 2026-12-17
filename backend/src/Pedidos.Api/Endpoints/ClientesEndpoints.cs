using Pedidos.Api.Endpoints.Clientes;
using Pedidos.Api.Endpoints.Listas;
using Pedidos.Api.Endpoints.Validacao;
using Pedidos.Api.Middlewares;
using Pedidos.Application.Clientes.AlterarCliente;
using Pedidos.Application.Clientes.CadastrarCliente;
using Pedidos.Application.Clientes.ExcluirCliente;
using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Clientes.ObterCliente;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints;

public static class ClientesEndpoints
{
    public const string Rota = "/customers";

    public static IEndpointRouteBuilder MapClientes(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup(Rota).WithTags("Clientes");

        grupo.MapGet(string.Empty, ListarAsync)
            .Produces<ClienteResponse[]>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapPost(string.Empty, CadastrarAsync)
            .ComIdempotencia<CadastrarClienteRequest, ClienteResponse>()
            .Produces<ClienteResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        grupo.MapGet("/{id:guid}", ObterAsync)
            .Produces<ClienteResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapPut("/{id:guid}", AlterarAsync)
            .Produces<ClienteResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapDelete("/{id:guid}", ExcluirAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return rotas;
    }

    private static async Task<IResult> ListarAsync(
        string? busca,
        string? nome,
        [OrdemDeClientesValida] string? ordem,
        [PaginaValida] int? pagina,
        [TamanhoDePaginaValido] int? tamanho,
        ListarClientesHandler handler,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new ListarClientesFiltro(busca, nome, ordem, pagina, tamanho),
            cancellationToken);

        return resultado.ParaResposta(clientes => clientes.ParaResposta(http.Response, ClienteResponse.De));
    }

    private static async Task<IResult> CadastrarAsync(
        CadastrarClienteRequest requisicao,
        CadastrarClienteHandler handler,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new CadastrarClienteComando(requisicao.Nome, requisicao.Email),
            cancellationToken);

        return resultado.ParaResposta(cliente => TypedResults.Created($"{Rota}/{cliente.Id}", ClienteResponse.De(cliente)));
    }

    private static async Task<IResult> ObterAsync(Guid id, ObterClienteHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(new ClienteId(id), cancellationToken);

        return resultado.ParaResposta(cliente => TypedResults.Ok(ClienteResponse.De(cliente)));
    }

    private static async Task<IResult> AlterarAsync(
        Guid id,
        AlterarClienteRequest requisicao,
        AlterarClienteHandler handler,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new AlterarClienteComando(new ClienteId(id), requisicao.Nome, requisicao.Email),
            cancellationToken);

        return resultado.ParaResposta(cliente => TypedResults.Ok(ClienteResponse.De(cliente)));
    }

    private static async Task<IResult> ExcluirAsync(Guid id, ExcluirClienteHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(new ClienteId(id), cancellationToken);

        return resultado.ParaResposta(() => TypedResults.NoContent());
    }
}
