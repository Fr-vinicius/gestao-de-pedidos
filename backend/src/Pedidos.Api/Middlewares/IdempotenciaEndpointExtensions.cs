namespace Pedidos.Api.Middlewares;

internal static class IdempotenciaEndpointExtensions
{
    /// <summary>
    /// Para POST que cria: aplica o filtro e declara o header no contrato, sempre os dois juntos. O tipo
    /// da resposta é o do recurso criado: é por ele que o filtro lê o Location para repetir no reenvio.
    /// </summary>
    public static RouteHandlerBuilder ComIdempotencia<TRequisicao, TResposta>(this RouteHandlerBuilder rota) =>
        rota.AddEndpointFilter<Idempotencia<TRequisicao, TResposta>>().WithMetadata(ExigeChaveDeIdempotencia.Marca);
}
