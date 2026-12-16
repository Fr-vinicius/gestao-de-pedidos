using Pedidos.Application.Comum;

namespace Pedidos.Application.Pedidos.Integracao;

/// <summary>O status de um pedido mudou. Leva o nome do cliente e do produto para o aviso na tela.</summary>
public sealed record OrderStatusChanged(
    Guid PedidoId,
    Guid ContaId,
    string StatusAnterior,
    string StatusNovo,
    DateTime OcorridoEm,
    string ClienteNome,
    string ProdutoNome)
    : IEventoDeIntegracao
{
    public const string Tipo = "OrderStatusChanged";

    public string EventType => Tipo;

    public Guid CorrelationId => PedidoId;

    public int Versao => 1;
}
