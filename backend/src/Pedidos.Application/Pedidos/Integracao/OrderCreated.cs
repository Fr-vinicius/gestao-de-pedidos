using Pedidos.Application.Comum;

namespace Pedidos.Application.Pedidos.Integracao;

/// <summary>Um pedido foi criado. O CorrelationId é o id do pedido, como o enunciado pede.</summary>
public sealed record OrderCreated(Guid PedidoId, Guid ContaId, decimal Valor, DateTime DataCriacao)
    : IEventoDeIntegracao
{
    public const string Tipo = "OrderCreated";

    public string EventType => Tipo;

    public Guid CorrelationId => PedidoId;

    public int Versao => 1;
}
