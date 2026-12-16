using System.Text.Json;
using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Persistencia.Plataforma;

/// <summary>
/// Mensagem à espera de publicação. É gravada na mesma transação do agregado que gerou o evento, então
/// ou existem os dois, ou nenhum. O id da linha é o MessageId da mensagem na fila.
/// </summary>
public sealed class MensagemDoOutbox
{
    private static readonly JsonSerializerOptions FormatoDoContrato = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    private MensagemDoOutbox(
        Guid id,
        ContaId contaId,
        string tipo,
        int versao,
        string payload,
        Guid correlationId,
        string? traceparent,
        DateTimeOffset criadaEm)
    {
        Id = id;
        ContaId = contaId;
        Tipo = tipo;
        Versao = versao;
        Payload = payload;
        CorrelationId = correlationId;
        Traceparent = traceparent;
        CriadaEm = criadaEm;
    }

    public Guid Id { get; }

    public ContaId ContaId { get; }

    public string Tipo { get; }

    public int Versao { get; }

    public string Payload { get; }

    public Guid CorrelationId { get; }

    public string? Traceparent { get; }

    public DateTimeOffset CriadaEm { get; }

    public DateTimeOffset? EnviadaEm { get; }

    public int Tentativas { get; }

    public string? UltimoErro { get; }

    public static MensagemDoOutbox De(IEventoDeIntegracao evento, string? traceparent, DateTimeOffset agora) =>
        new(
            Guid.CreateVersion7(agora),
            new ContaId(evento.ContaId),
            evento.EventType,
            evento.Versao,
            // Pelo tipo concreto: pela interface, o corpo sairia só com os campos comuns.
            JsonSerializer.Serialize(evento, evento.GetType(), FormatoDoContrato),
            evento.CorrelationId,
            traceparent,
            agora);
}
