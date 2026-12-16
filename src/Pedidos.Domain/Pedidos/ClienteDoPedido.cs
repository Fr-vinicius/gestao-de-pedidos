using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Pedidos;

/// <summary>O cliente como estava no momento da venda. Mudar o cadastro depois não muda o pedido.</summary>
public sealed record ClienteDoPedido(ClienteId Id, NomeDoCliente Nome);
