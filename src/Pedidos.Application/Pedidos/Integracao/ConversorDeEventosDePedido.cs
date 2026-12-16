using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;

namespace Pedidos.Application.Pedidos.Integracao;

/// <summary>Converte o evento de domínio do pedido na mensagem pública que vai para a fila.</summary>
public static class ConversorDeEventosDePedido
{
    public static IEventoDeIntegracao Converter(EventoDeDominio evento) => evento switch
    {
        // As datas saem como DateTime em UTC para o JSON terminar em "Z", como o contrato mostra.
        PedidoCriado criado => new OrderCreated(
            criado.PedidoId.Valor,
            criado.ContaId.Valor,
            criado.Valor.Valor,
            criado.DataCriacao.UtcDateTime),

        StatusDoPedidoAlterado alterado => new OrderStatusChanged(
            alterado.PedidoId.Valor,
            alterado.ContaId.Valor,
            alterado.StatusAnterior.ToString(),
            alterado.StatusNovo.ToString(),
            alterado.OcorridoEm.UtcDateTime,
            alterado.ClienteNome.Valor,
            alterado.ProdutoNome.Valor),

        // Evento novo sem mensagem definida é defeito de programação: sem isto ele sumiria em silêncio.
        _ => throw new InvalidOperationException(
            $"Evento de domínio sem evento de integração: {evento.GetType().Name}."),
    };
}
