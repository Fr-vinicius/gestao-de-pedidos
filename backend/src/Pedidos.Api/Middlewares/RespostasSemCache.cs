namespace Pedidos.Api.Middlewares;

/// <summary>
/// Resposta das rotas de sessão nunca fica em cache, nem do navegador nem de proxy: a de sucesso leva
/// token. Fica no pipeline, e não num filtro do grupo, porque parte das respostas sai antes do endpoint
/// (corpo ilegível, validação, sessão ausente, limite estourado) e o filtro não as veria.
/// </summary>
public static class RespostasSemCache
{
    public static IApplicationBuilder UseRespostasSemCache(this IApplicationBuilder app, PathString prefixo) =>
        app.Use((contexto, proximo) =>
        {
            if (contexto.Request.Path.StartsWithSegments(prefixo))
            {
                // Na hora de escrever, e não agora: o tratador de exceção limpa os headers antes do 500.
                contexto.Response.OnStarting(() =>
                {
                    contexto.Response.Headers.CacheControl = "no-store";
                    return Task.CompletedTask;
                });
            }

            return proximo(contexto);
        });
}
