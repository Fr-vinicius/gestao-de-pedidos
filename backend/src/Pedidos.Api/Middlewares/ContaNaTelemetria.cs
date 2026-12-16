using System.Diagnostics;
using Pedidos.Application.Comum;

namespace Pedidos.Api.Middlewares;

/// <summary>
/// Põe a conta da sessão no span da requisição e em todo log escrito durante ela, para o painel filtrar
/// por conta. Só o id: nada que identifique a pessoa. Requisição sem sessão passa sem nada.
/// </summary>
public static class ContaNaTelemetria
{
    public static IApplicationBuilder UseContaNaTelemetria(this IApplicationBuilder app) =>
        app.Use(async (contexto, proximo) =>
        {
            if (contexto.RequestServices.GetRequiredService<IContaAtual>().ContaId is not { } conta)
            {
                await proximo(contexto);
                return;
            }

            var id = conta.ToString();
            Activity.Current?.SetTag(Rastreamento.ContaId, id);

            var logger = contexto.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ContaNaTelemetria));
            using (logger.BeginScope(new Dictionary<string, object> { [Rastreamento.ContaId] = id }))
            {
                await proximo(contexto);
            }
        });
}
