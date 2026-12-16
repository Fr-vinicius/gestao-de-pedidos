using System.Diagnostics;
using Pedidos.Application.Comum;
using RabbitMQ.Client.Events;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Os spans da mensageria. O trace de um pedido atravessa o banco e a fila: a publicação é filha do
/// traceparent que o outbox guardou junto da mensagem (o da requisição ou da transição que a criou), e
/// o consumo é filho do traceparent que a publicação pôs no header. Os atributos levam ids, nunca o
/// corpo da mensagem.
/// </summary>
public static class RastreamentoDaMensageria
{
    public const string Fonte = "Pedidos.Mensageria";

    private const string Sistema = "messaging.system";
    private const string Operacao = "messaging.operation.type";
    private const string Destino = "messaging.destination.name";
    private const string ChaveDeRoteamento = "messaging.rabbitmq.destination.routing_key";
    private const string MessageId = "messaging.message.id";
    private const string CorrelationId = "messaging.message.conversation_id";

    private static readonly ActivitySource Atividades = new(Fonte);

    internal static Activity? IniciarPublicacao(LinhaDoOutbox linha) =>
        Atividades.StartActivity($"publicar {linha.Tipo}", ActivityKind.Producer, ContextoDe(linha.Traceparent))
            ?.SetTag(Sistema, "rabbitmq")
            .SetTag(Operacao, "send")
            .SetTag(Destino, Topologia.ExchangeDePedidos)
            .SetTag(MessageId, linha.Id.ToString())
            .SetTag(CorrelationId, linha.CorrelationId.ToString())
            .SetTag(Rastreamento.ContaId, linha.ContaId.ToString())
            .SetTag(Rastreamento.PedidoId, linha.CorrelationId.ToString());

    /// <param name="tipo">O tipo que a fila recebe. Vem de quem consome, e não da mensagem, para o nome do span não variar com o que chega.</param>
    internal static Activity? IniciarConsumo(string tipo, BasicDeliverEventArgs entrega)
    {
        var traceparent = CabecalhosDaMensagem.LerTexto(entrega.BasicProperties.Headers, CabecalhosDaMensagem.Traceparent);

        return Atividades.StartActivity($"consumir {tipo}", ActivityKind.Consumer, ContextoDe(traceparent))
            ?.SetTag(Sistema, "rabbitmq")
            .SetTag(Operacao, "process")
            .SetTag(Destino, entrega.Exchange)
            .SetTag(ChaveDeRoteamento, entrega.RoutingKey)
            .SetTag(MessageId, entrega.BasicProperties.MessageId)
            .SetTag(CorrelationId, entrega.BasicProperties.CorrelationId);
    }

    // Sem traceparent legível, o span abre um trace novo, e a mensagem é processada do mesmo jeito.
    private static ActivityContext ContextoDe(string? traceparent) =>
        ActivityContext.TryParse(traceparent, traceState: null, isRemote: true, out var contexto) ? contexto : default;
}
