using Microsoft.Extensions.Logging;
using Pedidos.Application.Pedidos.ProcessarPedido;
using Pedidos.Domain.Comum;

namespace Pedidos.Infrastructure.Mensageria;

// Os logs levam ids e códigos de erro, nunca o corpo da mensagem nem nome de cliente ou de produto.
internal static partial class LogDaMensageria
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox: mensagens sem publicar neste ciclo: {Falhas}. Nova tentativa no próximo ciclo.")]
    public static partial void PublicacaoComFalhas(this ILogger logger, int falhas, Exception erro);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox: ciclo de publicação interrompido.")]
    public static partial void CicloDoOutboxFalhou(this ILogger logger, Exception erro);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Consumo de pedidos não iniciado. Nova tentativa em {Espera}.")]
    public static partial void ConsumoNaoIniciado(this ILogger logger, TimeSpan espera, Exception erro);

    [LoggerMessage(Level = LogLevel.Information, Message = "Consumo de pedidos iniciado na fila {Fila}.")]
    public static partial void ConsumoIniciado(this ILogger logger, string fila);

    [LoggerMessage(Level = LogLevel.Information, Message = "Mensagem {MessageId} do pedido {PedidoId}: {Desfecho}.")]
    public static partial void MensagemProcessada(
        this ILogger logger,
        Guid messageId,
        PedidoId pedidoId,
        DesfechoDoProcessamento desfecho);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Mensagem {MessageId} do pedido {PedidoId} recusada: {Codigo}. Enviada para a DLQ.")]
    public static partial void MensagemRecusada(this ILogger logger, Guid messageId, PedidoId pedidoId, string codigo);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Mensagem {MessageId} sem os dados de uma OrderCreated. Enviada para a DLQ.")]
    public static partial void MensagemInvalida(this ILogger logger, string? messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Mensagem {MessageId} do pedido {PedidoId} falhou na tentativa {Tentativa}. Enviada para {Destino}.")]
    public static partial void ProcessamentoFalhou(
        this ILogger logger,
        Guid messageId,
        PedidoId pedidoId,
        int tentativa,
        string destino,
        Exception erro);

    [LoggerMessage(Level = LogLevel.Information, Message = "Mensagem {MessageId} interrompida pela parada do worker. Volta para a fila sem confirmação.")]
    public static partial void ProcessamentoInterrompido(this ILogger logger, Guid messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Resposta ao broker não enviada. Sem confirmação, a mensagem volta para a fila.")]
    public static partial void RespostaAoBrokerFalhou(this ILogger logger, Exception erro);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Consumo dos avisos de status não iniciado. Nova tentativa em {Espera}.")]
    public static partial void ConsumoDeStatusNaoIniciado(this ILogger logger, TimeSpan espera, Exception erro);

    [LoggerMessage(Level = LogLevel.Information, Message = "Consumo dos avisos de status iniciado na fila {Fila}.")]
    public static partial void ConsumoDeStatusIniciado(this ILogger logger, string fila);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Aviso {MessageId} sem os dados de uma OrderStatusChanged ou sem a mesma conta no header e no corpo. Descartado.")]
    public static partial void AvisoDeStatusDescartado(this ILogger logger, string? messageId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Confirmação de aviso de status não enviada ao broker.")]
    public static partial void ConfirmacaoDeAvisoFalhou(this ILogger logger, Exception erro);
}
