using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Analises;

/// <summary>O pedido resumido que a ferramenta de lista devolve, com os nomes do momento da venda.</summary>
public sealed record PedidoAnalisado(
    PedidoId Id,
    string Cliente,
    string Produto,
    decimal Valor,
    StatusDoPedido Status,
    DateTimeOffset DataCriacao);
