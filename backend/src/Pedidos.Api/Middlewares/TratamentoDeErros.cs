using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// Todo erro sai em ProblemDetails (RFC 9457) com trace_id: o erro de domínio convertido, a entrada
/// inválida, a exceção não tratada e as respostas que o próprio framework gera (401, 404, 429).
/// </summary>
public static class TratamentoDeErros
{
    private const string TituloDeValidacao = "Dados inválidos.";

    // O framework escreve o título em inglês. Quem lê a resposta é a tela, em português.
    private static readonly Dictionary<int, string> TitulosDoFramework = new()
    {
        [StatusCodes.Status400BadRequest] = "Requisição inválida. Conferir o formato do corpo enviado.",
        [StatusCodes.Status401Unauthorized] = "Sessão ausente ou expirada. Entrar novamente para continuar.",
        [StatusCodes.Status403Forbidden] = "Acesso não permitido.",
        [StatusCodes.Status404NotFound] = "Recurso não encontrado.",
        [StatusCodes.Status405MethodNotAllowed] = "Método não permitido nesta rota.",
        [StatusCodes.Status415UnsupportedMediaType] = "Formato não aceito. Enviar o corpo em JSON.",
        [StatusCodes.Status429TooManyRequests] = "Muitas requisições. Aguardar antes de tentar novamente.",
        [StatusCodes.Status500InternalServerError] = "Erro inesperado. Tentar novamente em instantes.",
    };

    public static IServiceCollection AddTratamentoDeErros(this IServiceCollection services)
    {
        services.AddProblemDetails(opcoes => opcoes.CustomizeProblemDetails = contexto =>
        {
            var problema = contexto.ProblemDetails;

            if (problema is HttpValidationProblemDetails validacao)
            {
                validacao.Title = TituloDeValidacao;
                validacao.Errors = ComOsNomesDoJson(validacao.Errors, contexto.HttpContext);
            }
            else if (!problema.Extensions.ContainsKey(ConversorDeErros.ExtensaoDoCodigo)
                && TitulosDoFramework.TryGetValue(problema.Status ?? 0, out var titulo))
            {
                // Erro de domínio já chega com a própria mensagem e não passa por aqui.
                problema.Title = titulo;
            }
        });

        // Corpo ilegível responde 400 em qualquer ambiente. O padrão do framework, em desenvolvimento,
        // é lançar exceção, e a mesma requisição responderia 500 numa máquina e 400 na outra.
        services.Configure<RouteHandlerOptions>(opcoes => opcoes.ThrowOnBadRequest = false);

        return services;
    }

    // A validação do framework devolve o nome da propriedade em C# ("NomeDaConta"). Quem enviou o campo
    // o conhece pelo nome do JSON ("nome_da_conta"), então a chave segue a mesma política do corpo.
    private static Dictionary<string, string[]> ComOsNomesDoJson(IDictionary<string, string[]> erros, HttpContext http)
    {
        var politica = http.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions.PropertyNamingPolicy;

        return erros.ToDictionary(
            erro => politica is null ? erro.Key : string.Join('.', erro.Key.Split('.').Select(politica.ConvertName)),
            erro => erro.Value);
    }

    public static IApplicationBuilder UseTratamentoDeErros(this IApplicationBuilder app)
    {
        // A exceção não tratada é registrada no log com o trace_id, e a resposta nunca leva o stack trace.
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        return app;
    }
}
