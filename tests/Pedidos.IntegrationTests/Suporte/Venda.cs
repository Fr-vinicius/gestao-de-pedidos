using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Um cliente, um produto e um pedido pendente da mesma conta, já gravados.</summary>
internal sealed record Venda(ContaId Conta, Cliente Cliente, Produto Produto, Pedido Pedido);
