namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// O pedido como chegou. Cliente e produto vêm, cada um, de uma de duas formas: em texto (o nome) ou
/// pelo id do cadastro.
/// </summary>
public sealed record CriarPedidoComando(
    string? Cliente,
    Guid? ClienteId,
    string? Produto,
    Guid? ProdutoId,
    decimal? Valor);
