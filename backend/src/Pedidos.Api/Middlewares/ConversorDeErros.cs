using Microsoft.AspNetCore.Http.HttpResults;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// O único lugar em que um erro de domínio vira resposta HTTP. Olha só o tipo do erro: endpoint
/// nenhum escolhe status nem monta o corpo de um erro.
/// </summary>
public static class ConversorDeErros
{
    public const string ExtensaoDoCodigo = "codigo";

    public static IResult ParaResposta<T>(this Resultado<T> resultado, Func<T, IResult> sucesso) =>
        resultado.Falhou ? resultado.Erro.ParaProblema() : sucesso(resultado.Valor);

    public static IResult ParaResposta(this Resultado resultado, Func<IResult> sucesso) =>
        resultado.Falhou ? resultado.Erro.ParaProblema() : sucesso();

    // O que o erro traz para quem vai corrigir a requisição (o campo, os candidatos) sai ao lado do
    // código, com os nomes que o próprio erro deu.
    public static ProblemHttpResult ParaProblema(this ErroDeDominio erro) =>
        TypedResults.Problem(
            title: erro.Mensagem,
            detail: erro.Detalhe,
            statusCode: StatusDe(erro.Tipo),
            extensions: erro.Dados.Prepend(new(ExtensaoDoCodigo, erro.Codigo)));

    public static int StatusDe(TipoDeErro tipo) => tipo switch
    {
        TipoDeErro.Validacao => StatusCodes.Status400BadRequest,
        TipoDeErro.NaoAutorizado => StatusCodes.Status401Unauthorized,
        TipoDeErro.NaoEncontrado => StatusCodes.Status404NotFound,
        TipoDeErro.Conflito => StatusCodes.Status409Conflict,
        TipoDeErro.RegraDeNegocio => StatusCodes.Status422UnprocessableEntity,
        TipoDeErro.Indisponivel => StatusCodes.Status503ServiceUnavailable,

        // Tipo novo sem resposta definida é defeito de programação: melhor falhar alto do que responder qualquer coisa.
        _ => throw new InvalidOperationException($"Tipo de erro sem resposta definida: {tipo}."),
    };
}
