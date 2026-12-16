using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Domain.Comum;
using RabbitMQ.Client;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// O que o worker precisa de uma mensagem OrderCreated, lido das propriedades e dos headers: o id da
/// mensagem, o pedido (o CorrelationId), a conta e quantas vezes ela já voltou pelo retry.
/// </summary>
internal sealed record MensagemRecebida(Guid MessageId, PedidoId PedidoId, ContaId ContaId, int Tentativas)
{
    /// <summary>Nulo quando falta um desses dados: repetir não resolve, e a mensagem vai para a DLQ.</summary>
    public static MensagemRecebida? Ler(IReadOnlyBasicProperties propriedades)
    {
        var conta = CabecalhosDaMensagem.LerTexto(propriedades.Headers, CabecalhosDaMensagem.ContaId);

        if (propriedades.Type != OrderCreated.Tipo
            || !Guid.TryParse(propriedades.MessageId, out var messageId)
            || !Guid.TryParse(propriedades.CorrelationId, out var pedido)
            || !Guid.TryParse(conta, out var contaId))
        {
            return null;
        }

        return new MensagemRecebida(
            messageId,
            new PedidoId(pedido),
            new ContaId(contaId),
            CabecalhosDaMensagem.LerTentativas(propriedades.Headers));
    }
}
