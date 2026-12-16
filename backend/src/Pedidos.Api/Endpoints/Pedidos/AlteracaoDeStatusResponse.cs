using Pedidos.Domain.Pedidos;

namespace Pedidos.Api.Endpoints.Pedidos;

// A primeira linha, da criação do pedido, não tem status anterior.
public sealed record AlteracaoDeStatusResponse(string? StatusAnterior, string StatusNovo, DateTimeOffset OcorridoEm)
{
    public static AlteracaoDeStatusResponse De(AlteracaoDeStatus alteracao) =>
        new(alteracao.StatusAnterior?.ToString(), alteracao.StatusNovo.ToString(), alteracao.OcorridoEm);
}
