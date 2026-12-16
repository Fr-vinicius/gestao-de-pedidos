using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Pedidos;

public sealed record PedidoCriado(
    PedidoId PedidoId,
    ContaId ContaId,
    Dinheiro Valor,
    DateTimeOffset DataCriacao)
    : EventoDeDominio(DataCriacao);
