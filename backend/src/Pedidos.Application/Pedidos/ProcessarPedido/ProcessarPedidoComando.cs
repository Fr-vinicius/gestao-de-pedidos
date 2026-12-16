using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.ProcessarPedido;

/// <summary>A mensagem OrderCreated recebida: o id dela, que torna o processamento idempotente, e o pedido.</summary>
public sealed record ProcessarPedidoComando(Guid MessageId, PedidoId PedidoId);
