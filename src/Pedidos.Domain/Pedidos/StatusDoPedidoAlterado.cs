using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Pedidos;

public sealed record StatusDoPedidoAlterado(
    PedidoId PedidoId,
    ContaId ContaId,
    StatusDoPedido StatusAnterior,
    StatusDoPedido StatusNovo,
    NomeDoCliente ClienteNome,
    NomeDoProduto ProdutoNome,
    DateTimeOffset OcorridoEm)
    : EventoDeDominio(OcorridoEm);
