using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Application.Pedidos.ProcessarPedido;
using Pedidos.Domain.Comum;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Consome as mensagens OrderCreated e entrega cada uma ao caso de uso ProcessarPedido, com a conta da
/// mensagem na sessão. Aqui fica só o que é do broker: a confirmação, que sai depois da gravação, e o
/// destino de cada falha. Erro de domínio vai direto para a DLQ, porque repetir não muda o resultado.
/// Erro de infraestrutura volta pelas filas de retry e, esgotadas as tentativas, vai para a DLQ.
/// </summary>
public sealed class ConsumidorDePedidos(
    ConexaoDoRabbitMq conexao,
    Topologia topologia,
    IServiceScopeFactory escopos,
    MetricasDaMensageria metricas,
    TimeProvider relogio,
    ILogger<ConsumidorDePedidos> logger)
    : BackgroundService
{
    /// <summary>Mensagens em andamento ao mesmo tempo: a espera de um pedido não segura os outros.</summary>
    public const ushort Simultaneas = 10;

    private const string MotivoDeMensagemInvalida = "mensagem.invalida";

    private static readonly TimeSpan EsperaParaTentarDeNovo = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan PrazoParaTerminar = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _vagas = new(Simultaneas, Simultaneas);

    // O canal não é dividido entre threads sem exclusão: confirmações num, republicações no outro.
    private readonly SemaphoreSlim _respostas = new(1, 1);
    private readonly SemaphoreSlim _republicacoes = new(1, 1);

    private IChannel? _consumo;
    private IChannel? _republicacao;

    /// <summary>O canal de consumo está aberto. Durante a recuperação automática, não está.</summary>
    public bool Consumindo => _consumo is { IsOpen: true };

    public override void Dispose()
    {
        _consumo?.Dispose();
        _republicacao?.Dispose();
        _vagas.Dispose();
        _respostas.Dispose();
        _republicacoes.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var etiqueta = await ComecarAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            await PararAsync(etiqueta);
        }
    }

    private async Task<string> ComecarAsync(CancellationToken parada)
    {
        while (true)
        {
            try
            {
                var aberta = await conexao.ObterAsync(parada);
                _republicacao = await aberta.CreateChannelAsync(
                    new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
                    parada);
                _consumo = await aberta.CreateChannelAsync(
                    new CreateChannelOptions(
                        publisherConfirmationsEnabled: false,
                        publisherConfirmationTrackingEnabled: false,
                        consumerDispatchConcurrency: Simultaneas),
                    parada);

                await topologia.DeclararAsync(_consumo, parada);
                await _consumo.BasicQosAsync(prefetchSize: 0, prefetchCount: Simultaneas, global: false, parada);

                var consumidor = new AsyncEventingBasicConsumer(_consumo);
                consumidor.ReceivedAsync += (_, entrega) => TratarAsync(entrega, parada);
                var etiqueta = await _consumo.BasicConsumeAsync(Topologia.FilaDeProcessamento, autoAck: false, consumidor, parada);

                logger.ConsumoIniciado(Topologia.FilaDeProcessamento);
                return etiqueta;
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                // Broker fora do ar na subida: a recuperação automática só vale para conexão já aberta.
                logger.ConsumoNaoIniciado(EsperaParaTentarDeNovo, erro);
                await FecharCanaisAsync();
                await Task.Delay(EsperaParaTentarDeNovo, relogio, parada);
            }
        }
    }

    // Para de receber, espera as mensagens em andamento saírem e fecha os canais. As que foram
    // interrompidas na espera saem sem confirmação e voltam para a fila quando o canal fecha.
    private async Task PararAsync(string etiqueta)
    {
        if (_consumo is { IsOpen: true } consumo)
        {
            await consumo.BasicCancelAsync(etiqueta, noWait: false, CancellationToken.None);
        }

        using var prazo = new CancellationTokenSource(PrazoParaTerminar, relogio);
        try
        {
            for (var vaga = 0; vaga < Simultaneas; vaga++)
            {
                await _vagas.WaitAsync(prazo.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Prazo esgotado: o que ainda estiver em andamento volta para a fila quando o canal fechar.
        }

        await FecharCanaisAsync();
    }

    private async Task FecharCanaisAsync()
    {
        foreach (var canal in new[] { _consumo, _republicacao })
        {
            if (canal is not null)
            {
                await canal.DisposeAsync();
            }
        }

        _consumo = null;
        _republicacao = null;
    }

    private async Task TratarAsync(BasicDeliverEventArgs entrega, CancellationToken parada)
    {
        await _vagas.WaitAsync(CancellationToken.None);
        try
        {
            await TratarEntregaAsync(entrega, parada);
        }
        catch (OperationCanceledException) when (parada.IsCancellationRequested)
        {
            // Parada do worker: sem confirmação, a mensagem volta para a fila.
        }
        catch (Exception erro)
        {
            // Confirmação ou republicação que não chegou ao broker: sem confirmação, a mensagem volta
            // para a fila quando o canal fechar ou for recuperado, e o consumidor idempotente a reconhece.
            logger.RespostaAoBrokerFalhou(erro);
        }
        finally
        {
            _vagas.Release();
        }
    }

    private async Task TratarEntregaAsync(BasicDeliverEventArgs entrega, CancellationToken parada)
    {
        // As transições do caso de uso e as gravações delas ficam dentro deste span, no trace de quem criou o pedido.
        using var consumo = RastreamentoDaMensageria.IniciarConsumo(OrderCreated.Tipo, entrega);

        if (MensagemRecebida.Ler(entrega.BasicProperties) is not { } mensagem)
        {
            consumo?.SetStatus(ActivityStatusCode.Error, MotivoDeMensagemInvalida);
            logger.MensagemInvalida(entrega.BasicProperties.MessageId);
            var tentativas = CabecalhosDaMensagem.LerTentativas(entrega.BasicProperties.Headers);
            await EncaminharAsync(entrega, Topologia.ExchangeDeDeadLetter, string.Empty, tentativas, MotivoDeMensagemInvalida);
            return;
        }

        var conta = mensagem.ContaId.ToString();
        var pedido = mensagem.PedidoId.ToString();
        consumo?.SetTag(Rastreamento.ContaId, conta).SetTag(Rastreamento.PedidoId, pedido);

        // Todo log desta entrega, inclusive os do banco, leva a conta e o pedido.
        using var escopoDoLog = logger.BeginScope(new Dictionary<string, object>
        {
            [Rastreamento.ContaId] = conta,
            [Rastreamento.PedidoId] = pedido,
        });

        Resultado<DesfechoDoProcessamento> resultado;
        try
        {
            resultado = await ProcessarAsync(mensagem, parada);
        }
        catch (OperationCanceledException) when (parada.IsCancellationRequested)
        {
            logger.ProcessamentoInterrompido(mensagem.MessageId);
            return;
        }
        catch (Exception erro)
        {
            consumo?.SetStatus(ActivityStatusCode.Error, erro.GetType().Name);
            await TentarDeNovoAsync(entrega, mensagem, erro);
            return;
        }

        if (resultado.Falhou)
        {
            consumo?.SetStatus(ActivityStatusCode.Error, resultado.Erro.Codigo);
            logger.MensagemRecusada(mensagem.MessageId, mensagem.PedidoId, resultado.Erro.Codigo);
            await EncaminharAsync(entrega, Topologia.ExchangeDeDeadLetter, string.Empty, mensagem.Tentativas, resultado.Erro.Codigo);
            return;
        }

        // A confirmação sai só depois de o caso de uso gravar o Finalizado.
        await ResponderAsync(canal => canal.BasicAckAsync(entrega.DeliveryTag, multiple: false));
        logger.MensagemProcessada(mensagem.MessageId, mensagem.PedidoId, resultado.Valor);
    }

    private async Task<Resultado<DesfechoDoProcessamento>> ProcessarAsync(MensagemRecebida mensagem, CancellationToken parada)
    {
        await using var escopo = escopos.CreateAsyncScope();

        // A conta entra antes de qualquer acesso ao banco: é ela que vai para a conexão e para o RLS.
        escopo.ServiceProvider.GetRequiredService<ContaDaMensagem>().Definir(mensagem.ContaId);
        var processar = escopo.ServiceProvider.GetRequiredService<ProcessarPedidoHandler>();

        return await processar.ExecutarAsync(new ProcessarPedidoComando(mensagem.MessageId, mensagem.PedidoId), parada);
    }

    private Task TentarDeNovoAsync(BasicDeliverEventArgs entrega, MensagemRecebida mensagem, Exception erro)
    {
        var motivo = erro.GetType().Name;

        if (mensagem.Tentativas < Topologia.FilasDeRetry.Count)
        {
            var fila = Topologia.FilasDeRetry[mensagem.Tentativas];
            logger.ProcessamentoFalhou(mensagem.MessageId, mensagem.PedidoId, mensagem.Tentativas, fila, erro);
            return EncaminharAsync(entrega, Topologia.ExchangePadrao, fila, mensagem.Tentativas + 1, motivo);
        }

        logger.ProcessamentoFalhou(mensagem.MessageId, mensagem.PedidoId, mensagem.Tentativas, Topologia.FilaDeDeadLetter, erro);
        return EncaminharAsync(entrega, Topologia.ExchangeDeDeadLetter, string.Empty, mensagem.Tentativas, motivo);
    }

    // Publica a mesma mensagem, com as mesmas propriedades, em outro destino, e só depois da confirmação
    // do broker confirma a original. Se a publicação falhar, a original volta para a fila: não se perde.
    private async Task EncaminharAsync(
        BasicDeliverEventArgs entrega,
        string exchange,
        string chaveDeRoteamento,
        int tentativas,
        string motivo)
    {
        var propriedades = new BasicProperties(entrega.BasicProperties)
        {
            Headers = new Dictionary<string, object?>(entrega.BasicProperties.Headers ?? new Dictionary<string, object?>())
            {
                [CabecalhosDaMensagem.Tentativas] = tentativas,
                [CabecalhosDaMensagem.Motivo] = motivo,
            },
        };

        try
        {
            await _republicacoes.WaitAsync(CancellationToken.None);
            try
            {
                var canal = _republicacao ?? throw new InvalidOperationException("Canal de republicação fechado.");
                await canal.BasicPublishAsync(exchange, chaveDeRoteamento, mandatory: true, propriedades, entrega.Body);
            }
            finally
            {
                _republicacoes.Release();
            }
        }
        catch (Exception erro)
        {
            logger.RespostaAoBrokerFalhou(erro);
            await ResponderAsync(canal => canal.BasicNackAsync(entrega.DeliveryTag, multiple: false, requeue: true));
            return;
        }

        if (exchange == Topologia.ExchangeDeDeadLetter)
        {
            metricas.RegistrarDlq(motivo);
        }
        else
        {
            metricas.RegistrarRetry(motivo);
        }

        await ResponderAsync(canal => canal.BasicAckAsync(entrega.DeliveryTag, multiple: false));
    }

    private async Task ResponderAsync(Func<IChannel, ValueTask> resposta)
    {
        await _respostas.WaitAsync(CancellationToken.None);
        try
        {
            var canal = _consumo ?? throw new InvalidOperationException("Canal de consumo fechado.");
            await resposta(canal);
        }
        finally
        {
            _respostas.Release();
        }
    }
}
