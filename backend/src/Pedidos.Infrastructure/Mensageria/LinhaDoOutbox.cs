namespace Pedidos.Infrastructure.Mensageria;

/// <summary>Uma mensagem pendente do outbox, como o publicador a lê.</summary>
internal sealed record LinhaDoOutbox(
    Guid Id,
    Guid ContaId,
    string Tipo,
    int Versao,
    string Payload,
    Guid CorrelationId,
    string? Traceparent);
