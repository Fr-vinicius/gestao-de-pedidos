namespace Pedidos.Domain.Pedidos;

/// <summary>
/// Uma linha do histórico de status. A primeira, da criação do pedido, não tem status anterior.
/// </summary>
public sealed record AlteracaoDeStatus(
    StatusDoPedido? StatusAnterior,
    StatusDoPedido StatusNovo,
    DateTimeOffset OcorridoEm);
