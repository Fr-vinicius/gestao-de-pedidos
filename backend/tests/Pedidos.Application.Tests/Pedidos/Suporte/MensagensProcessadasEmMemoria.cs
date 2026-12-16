using Pedidos.Application.Comum;

namespace Pedidos.Application.Tests.Pedidos.Suporte;

/// <summary>As mensagens registradas como processadas, com o consumidor e o momento do registro.</summary>
internal sealed class MensagensProcessadasEmMemoria : IMensagensProcessadas
{
    public List<(string Consumidor, Guid MessageId, DateTimeOffset ProcessadaEm)> Registradas { get; } = [];

    public Task<bool> JaProcessadaAsync(string consumidor, Guid messageId, CancellationToken cancellationToken) =>
        Task.FromResult(Registradas.Any(registro => registro.Consumidor == consumidor && registro.MessageId == messageId));

    public void Registrar(string consumidor, Guid messageId, DateTimeOffset agora) =>
        Registradas.Add((consumidor, messageId, agora));
}
