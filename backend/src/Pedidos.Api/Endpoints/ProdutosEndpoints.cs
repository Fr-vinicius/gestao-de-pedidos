using Pedidos.Api.Endpoints.Listas;
using Pedidos.Api.Endpoints.Produtos;
using Pedidos.Api.Endpoints.Validacao;
using Pedidos.Api.Middlewares;
using Pedidos.Application.Catalogo.AlterarProduto;
using Pedidos.Application.Catalogo.CadastrarProduto;
using Pedidos.Application.Catalogo.ExcluirProduto;
using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Catalogo.ObterProduto;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Endpoints;

public static class ProdutosEndpoints
{
    public const string Rota = "/products";

    public static IEndpointRouteBuilder MapProdutos(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup(Rota).WithTags("Produtos");

        grupo.MapGet(string.Empty, ListarAsync)
            .Produces<ProdutoResponse[]>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapPost(string.Empty, CadastrarAsync)
            .ComIdempotencia<CadastrarProdutoRequest, ProdutoResponse>()
            .Produces<ProdutoResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        grupo.MapGet("/{id:guid}", ObterAsync)
            .Produces<ProdutoResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapPut("/{id:guid}", AlterarAsync)
            .Produces<ProdutoResponse>()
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
        [OrdemDeProdutosValida] string? ordem,
        [PaginaValida] int? pagina,
        [TamanhoDePaginaValido] int? tamanho,
        ListarProdutosHandler handler,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new ListarProdutosFiltro(busca, nome, ordem, pagina, tamanho),
            cancellationToken);

        return resultado.ParaResposta(produtos => produtos.ParaResposta(http.Response, ProdutoResponse.De));
    }

    private static async Task<IResult> CadastrarAsync(
        CadastrarProdutoRequest requisicao,
        CadastrarProdutoHandler handler,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new CadastrarProdutoComando(requisicao.Nome, requisicao.Preco),
            cancellationToken);

        return resultado.ParaResposta(produto => TypedResults.Created($"{Rota}/{produto.Id}", ProdutoResponse.De(produto)));
    }

    private static async Task<IResult> ObterAsync(Guid id, ObterProdutoHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(new ProdutoId(id), cancellationToken);

        return resultado.ParaResposta(produto => TypedResults.Ok(ProdutoResponse.De(produto)));
    }

    private static async Task<IResult> AlterarAsync(
        Guid id,
        AlterarProdutoRequest requisicao,
        AlterarProdutoHandler handler,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(
            new AlterarProdutoComando(new ProdutoId(id), requisicao.Nome, requisicao.Preco),
            cancellationToken);

        return resultado.ParaResposta(produto => TypedResults.Ok(ProdutoResponse.De(produto)));
    }

    private static async Task<IResult> ExcluirAsync(Guid id, ExcluirProdutoHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(new ProdutoId(id), cancellationToken);

        return resultado.ParaResposta(() => TypedResults.NoContent());
    }
}
