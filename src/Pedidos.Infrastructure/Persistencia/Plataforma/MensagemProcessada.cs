namespace Pedidos.Infrastructure.Persistencia.Plataforma;

/// <summary>Registro de que um consumidor já concluiu uma mensagem, para a reentrega não repetir o trabalho.</summary>
public sealed class MensagemProcessada(string consumidor, Guid messageId, DateTimeOffset processadaEm)
{
    public string Consumidor { get; } = consumidor;

    public Guid MessageId { get; } = messageId;

    public DateTimeOffset ProcessadaEm { get; } = processadaEm;
}
