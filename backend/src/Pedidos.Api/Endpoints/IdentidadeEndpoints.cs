using Pedidos.Api.Endpoints.Identidade;
using Pedidos.Api.Middlewares;
using Pedidos.Application.Identidade.Entrar;
using Pedidos.Application.Identidade.ObterSessaoAtual;
using Pedidos.Application.Identidade.RegistrarConta;
using Pedidos.Application.Identidade.RenovarSessao;
using Pedidos.Application.Identidade.Sair;

namespace Pedidos.Api.Endpoints;

public static class IdentidadeEndpoints
{
    public static IEndpointRouteBuilder MapIdentidade(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup("/auth")
            .WithTags("Identidade")
            .AddEndpointFilter(NaoGuardarEmCacheAsync);

        grupo.MapPost("/register", RegistrarAsync)
            .AllowAnonymous()
            .RequireRateLimiting(LimitesDeRequisicao.Cadastro)
            .Produces<SessaoResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        grupo.MapPost("/login", EntrarAsync)
            .AllowAnonymous()
            .RequireRateLimiting(LimitesDeRequisicao.Login)
            .Produces<SessaoResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        grupo.MapPost("/refresh", RenovarAsync)
            .AllowAnonymous()
            .AddEndpointFilter<ConferenciaDeOrigem>()
            .Produces<SessaoResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        grupo.MapPost("/logout", SairAsync)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        grupo.MapGet("/me", ObterSessaoAtualAsync)
            .Produces<SessaoAtualResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return rotas;
    }

    private static async Task<IResult> RegistrarAsync(
        RegistrarContaRequest requisicao,
        RegistrarContaHandler handler,
        HttpContext http,
        ILoggerFactory logs,
        CancellationToken cancellationToken)
    {
        var comando = new RegistrarContaComando(requisicao.NomeDaConta, requisicao.Nome, requisicao.Email, requisicao.Senha);
        var resultado = await handler.ExecutarAsync(comando, cancellationToken);

        return resultado.ParaResposta(sessao =>
        {
            LoggerDe(logs).ContaRegistrada(MascaraDeEmail.Aplicar(requisicao.Email));
            CookieDeRefreshToken.Gravar(http.Response, sessao);
            return TypedResults.Created((string?)null, SessaoResponse.De(sessao));
        });
    }

    private static async Task<IResult> EntrarAsync(
        EntrarRequest requisicao,
        EntrarHandler handler,
        HttpContext http,
        ILoggerFactory logs,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(new EntrarComando(requisicao.Email, requisicao.Senha), cancellationToken);

        if (resultado.Falhou)
        {
            LoggerDe(logs).LoginRecusado(MascaraDeEmail.Aplicar(requisicao.Email), resultado.Erro.Codigo);
        }

        return resultado.ParaResposta(sessao =>
        {
            CookieDeRefreshToken.Gravar(http.Response, sessao);
            return TypedResults.Ok(SessaoResponse.De(sessao));
        });
    }

    private static async Task<IResult> RenovarAsync(
        RenovarSessaoHandler handler,
        HttpContext http,
        ILoggerFactory logs,
        CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(CookieDeRefreshToken.Ler(http.Request), cancellationToken);

        if (resultado.Falhou)
        {
            // O cookie que não vale mais sai do navegador, para ele não insistir no mesmo token.
            LoggerDe(logs).RenovacaoRecusada(resultado.Erro.Codigo);
            CookieDeRefreshToken.Apagar(http.Response);
        }

        return resultado.ParaResposta(sessao =>
        {
            CookieDeRefreshToken.Gravar(http.Response, sessao);
            return TypedResults.Ok(SessaoResponse.De(sessao));
        });
    }

    private static async Task<IResult> SairAsync(SairHandler handler, HttpContext http, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(CookieDeRefreshToken.Ler(http.Request), cancellationToken);

        return resultado.ParaResposta(() =>
        {
            CookieDeRefreshToken.Apagar(http.Response);
            return TypedResults.NoContent();
        });
    }

    private static async Task<IResult> ObterSessaoAtualAsync(ObterSessaoAtualHandler handler, CancellationToken cancellationToken)
    {
        var resultado = await handler.ExecutarAsync(cancellationToken);

        return resultado.ParaResposta(sessao => TypedResults.Ok(SessaoAtualResponse.De(sessao)));
    }

    // Resposta com token nunca fica guardada em cache, nem do navegador nem de proxy.
    private static async ValueTask<object?> NaoGuardarEmCacheAsync(
        EndpointFilterInvocationContext contexto,
        EndpointFilterDelegate proximo)
    {
        contexto.HttpContext.Response.Headers.CacheControl = "no-store";
        return await proximo(contexto);
    }

    private static ILogger LoggerDe(ILoggerFactory logs) => logs.CreateLogger(typeof(IdentidadeEndpoints));
}
