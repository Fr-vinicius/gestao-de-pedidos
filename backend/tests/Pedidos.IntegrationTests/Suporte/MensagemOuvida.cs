using System.Text;
using Pedidos.Infrastructure.Mensageria;
using RabbitMQ.Client;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Uma mensagem como chegou do broker: as propriedades, os headers em texto e o corpo.</summary>
public sealed record MensagemOuvida(
    string RoutingKey,
    string? MessageId,
    string? CorrelationId,
    string? Type,
    string? ContentType,
    bool Persistente,
    IReadOnlyDictionary<string, object?> Cabecalhos,
    string Corpo)
{
    public string? Cabecalho(string nome) => CabecalhosDaMensagem.LerTexto(Cabecalhos.ToDictionary(), nome);

    public int Tentativas => CabecalhosDaMensagem.LerTentativas(Cabecalhos.ToDictionary());

    public static MensagemOuvida De(string routingKey, IReadOnlyBasicProperties propriedades, ReadOnlyMemory<byte> corpo) =>
        new(
            routingKey,
            propriedades.MessageId,
            propriedades.CorrelationId,
            propriedades.Type,
            propriedades.ContentType,
            propriedades.Persistent,
            new Dictionary<string, object?>(propriedades.Headers ?? new Dictionary<string, object?>()),
            Encoding.UTF8.GetString(corpo.Span));
}
