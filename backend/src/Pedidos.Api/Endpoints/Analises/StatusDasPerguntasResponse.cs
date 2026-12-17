using Pedidos.Application.Analises.ObterStatusDasPerguntas;

namespace Pedidos.Api.Endpoints.Analises;

public sealed record StatusDasPerguntasResponse(bool Ativo)
{
    public static StatusDasPerguntasResponse De(StatusDasPerguntas status) => new(status.Ativo);
}
