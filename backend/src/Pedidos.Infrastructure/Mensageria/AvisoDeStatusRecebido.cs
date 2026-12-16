using System.Text.Json;
using Pedidos.Application.Pedidos.Integracao;
using RabbitMQ.Client;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Uma mensagem OrderStatusChanged lida para o tempo real: o corpo inteiro, que vai para a tela, e a
/// conta, que decide para quem. A conta precisa estar no header e no corpo, e ser a mesma nos dois.
/// </summary>
internal static class AvisoDeStatusRecebido
{
    /// <summary>Nulo quando a mensagem não é um aviso legível ou quando a conta falta ou diverge: sem conta certa, não há destino.</summary>
    public static OrderStatusChanged? Ler(IReadOnlyBasicProperties propriedades, ReadOnlyMemory<byte> corpo)
    {
        var conta = CabecalhosDaMensagem.LerTexto(propriedades.Headers, CabecalhosDaMensagem.ContaId);
        if (propriedades.Type != OrderStatusChanged.Tipo || !Guid.TryParse(conta, out var contaDoHeader))
        {
            return null;
        }

        OrderStatusChanged? aviso;
        try
        {
            aviso = JsonSerializer.Deserialize<OrderStatusChanged>(corpo.Span, FormatoDasMensagens.Json);
        }
        catch (JsonException)
        {
            return null;
        }

        return aviso is not null && aviso.ContaId == contaDoHeader && aviso.PedidoId != Guid.Empty ? aviso : null;
    }
}
