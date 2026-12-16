using System.Diagnostics;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Application.Pedidos.TempoReal;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Consome, na API, os avisos OrderStatusChanged da fila desta instância e os entrega ao distribuidor,
/// que os leva às telas da conta dona do pedido. É aviso de tela, e não dado: o que não dá para ler é
/// descartado com log, sem retry nem DLQ, e quem perdeu um aviso recupera na consulta completa que a
/// tela faz ao reconectar.
/// </summary>
public sealed class ConsumidorDeStatus(
    ConexaoDoRabbitMq conexao,
    Topologia topologia,
    IDistribuidorDeStatus distribuidor,
    TimeProvider relogio,
    ILogger<ConsumidorDeStatus> logger)
    : BackgroundService
{
    // Limita os avisos entregues e ainda sem confirmação: se a API ficar para trás, eles esperam no broker, e não na memória.
    private const ushort AvisosSemConfirmacao = 50;

    private static readonly TimeSpan EsperaParaTentarDeNovo = TimeSpan.FromSeconds(5);

    private IChannel? _canal;

    /// <summary>O canal de consumo está aberto, com a fila da instância ligada. Durante a recuperação automática, não está.</summary>
    public bool Consumindo => _canal is { IsOpen: true };

    public override void Dispose()
    {
        _canal?.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await ComecarAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Fechar o canal cancela o consumo. A fila some quando a conexão da instância fecha.
            await FecharCanalAsync();
        }
    }

    private async Task ComecarAsync(CancellationToken parada)
    {
        while (true)
        {
            IChannel? canal = null;
            try
            {
                var aberta = await conexao.ObterAsync(parada);

                // Um consumidor só por canal, com as entregas uma de cada vez: os avisos de um pedido
                // chegam à tela na ordem em que foram publicados (Processando antes de Finalizado).
                canal = await aberta.CreateChannelAsync(cancellationToken: parada);
                await topologia.DeclararAsync(canal, parada);
                var fila = await Topologia.DeclararFilaDaInstanciaAsync(canal, parada);
                await canal.BasicQosAsync(prefetchSize: 0, prefetchCount: AvisosSemConfirmacao, global: false, parada);

                var consumidor = new AsyncEventingBasicConsumer(canal);
                var deste = canal;
                consumidor.ReceivedAsync += (_, entrega) => TratarAsync(deste, entrega);
                await canal.BasicConsumeAsync(fila, autoAck: false, consumidor, parada);

                _canal = canal;
                logger.ConsumoDeStatusIniciado(fila);
                return;
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                // Broker fora do ar na subida: a recuperação automática só vale para conexão já aberta.
                logger.ConsumoDeStatusNaoIniciado(EsperaParaTentarDeNovo, erro);
                if (canal is not null)
                {
                    await canal.DisposeAsync();
                }

                await Task.Delay(EsperaParaTentarDeNovo, relogio, parada);
            }
        }
    }

    private async Task FecharCanalAsync()
    {
        if (_canal is { } canal)
        {
            _canal = null;
            await canal.DisposeAsync();
        }
    }

    private async Task TratarAsync(IChannel canal, BasicDeliverEventArgs entrega)
    {
        using var consumo = RastreamentoDaMensageria.IniciarConsumo(OrderStatusChanged.Tipo, entrega);

        if (AvisoDeStatusRecebido.Ler(entrega.BasicProperties, entrega.Body) is { } aviso)
        {
            consumo?.SetTag(Rastreamento.ContaId, aviso.ContaId.ToString()).SetTag(Rastreamento.PedidoId, aviso.PedidoId.ToString());
            distribuidor.Distribuir(aviso);
        }
        else
        {
            // Sem a conta certa não há destino. O aviso nunca vai para todas as telas.
            consumo?.SetStatus(ActivityStatusCode.Error, "mensagem.invalida");
            logger.AvisoDeStatusDescartado(entrega.BasicProperties.MessageId);
        }

        try
        {
            // Confirmado também quando descartado: repetir não torna a mensagem legível.
            await canal.BasicAckAsync(entrega.DeliveryTag, multiple: false);
        }
        catch (Exception erro)
        {
            // Sem a confirmação, o aviso volta para a fila desta instância se o canal for recuperado,
            // ou some junto com ela se a conexão cair. Os dois casos só afetam a tela, que reconsulta.
            logger.ConfirmacaoDeAvisoFalhou(erro);
        }
    }
}
