namespace Pedidos.Application.Comum;

/// <summary>
/// As mensagens que cada consumidor já concluiu. É a primeira trava contra a mesma mensagem entregue
/// duas vezes: a mensagem concluída só é confirmada, sem repetir o trabalho.
/// </summary>
public interface IMensagensProcessadas
{
    Task<bool> JaProcessadaAsync(string consumidor, Guid messageId, CancellationToken cancellationToken);

    /// <summary>Entra na próxima gravação da unidade de trabalho, junto do que o consumidor alterou.</summary>
    void Registrar(string consumidor, Guid messageId, DateTimeOffset agora);
}
