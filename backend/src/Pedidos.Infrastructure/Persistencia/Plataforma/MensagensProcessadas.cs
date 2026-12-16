using Microsoft.EntityFrameworkCore;
using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia.Plataforma;

internal sealed class MensagensProcessadas(PedidosDbContext contexto) : IMensagensProcessadas
{
    public Task<bool> JaProcessadaAsync(string consumidor, Guid messageId, CancellationToken cancellationToken) =>
        contexto.MensagensProcessadas.AnyAsync(
            mensagem => mensagem.Consumidor == consumidor && mensagem.MessageId == messageId,
            cancellationToken);

    public void Registrar(string consumidor, Guid messageId, DateTimeOffset agora) =>
        contexto.MensagensProcessadas.Add(new MensagemProcessada(consumidor, messageId, agora));
}
