using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Publica no broker as mensagens que o outbox guardou na mesma transação dos pedidos. A linha só é
/// marcada como enviada depois da confirmação do broker. Se o processo cair entre a confirmação e a
/// marcação, a mensagem sai de novo, e o consumidor a reconhece pelo id.
/// </summary>
public sealed class PublicadorDoOutbox(
    BancoDoOutbox banco,
    ConexaoDoRabbitMq conexao,
    Topologia topologia,
    MetricasDaMensageria metricas,
    TimeProvider relogio,
    ILogger<PublicadorDoOutbox> logger)
    : BackgroundService
{
    public const int TamanhoDoLote = 50;

    public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1);

    // Com a confirmação acompanhada pelo cliente, a publicação só termina quando o broker confirma, e
    // falha se ele recusar ou devolver a mensagem.
    private static readonly CreateChannelOptions ComConfirmacao = new(
        publisherConfirmationsEnabled: true,
        publisherConfirmationTrackingEnabled: true);

    private IChannel? _canal;

    /// <summary>Um ciclo: publica até um lote de pendentes e devolve quantas o broker confirmou.</summary>
    public async Task<int> PublicarPendentesAsync(CancellationToken cancellationToken)
    {
        await using var lote = await banco.ReservarLoteAsync(TamanhoDoLote, cancellationToken);
        metricas.RegistrarPendentes(lote.Pendentes);
        if (lote.Linhas.Count == 0)
        {
            return 0;
        }

        var publicadas = 0;
        Exception? ultimaFalha = null;
        foreach (var linha in lote.Linhas)
        {
            // A marcação também fica dentro do span: no trace, a gravação aparece logo depois da publicação.
            using var publicacao = RastreamentoDaMensageria.IniciarPublicacao(linha);
            try
            {
                await PublicarAsync(linha, publicacao?.Id ?? linha.Traceparent, cancellationToken);
                await lote.MarcarEnviadaAsync(linha.Id, relogio.GetUtcNow(), cancellationToken);
                publicadas++;
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                publicacao?.SetStatus(ActivityStatusCode.Error, erro.GetType().Name);
                await lote.RegistrarFalhaAsync(linha.Id, erro, cancellationToken);
                ultimaFalha = erro;
            }
        }

        await lote.ConfirmarAsync(cancellationToken);

        if (ultimaFalha is not null)
        {
            logger.PublicacaoComFalhas(lote.Linhas.Count - publicadas, ultimaFalha);
        }

        return publicadas;
    }

    public override void Dispose()
    {
        _canal?.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo, relogio);

        do
        {
            try
            {
                await PublicarPendentesAsync(stoppingToken);
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                // Banco fora do ar: nada foi marcado, e o próximo ciclo lê as mesmas linhas.
                logger.CicloDoOutboxFalhou(erro);
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken));
    }

    /// <param name="traceparent">O do span de publicação: quem consome abre o próprio span como filho dele.</param>
    private async Task PublicarAsync(LinhaDoOutbox linha, string? traceparent, CancellationToken cancellationToken)
    {
        var rota = Topologia.RotaDe(linha.Tipo);
        var canal = await ObterCanalAsync(cancellationToken);

        var cabecalhos = new Dictionary<string, object?>
        {
            [CabecalhosDaMensagem.ContaId] = linha.ContaId.ToString(),
            [CabecalhosDaMensagem.Versao] = linha.Versao,
            [CabecalhosDaMensagem.Tentativas] = 0,
        };
        if (traceparent is not null)
        {
            cabecalhos[CabecalhosDaMensagem.Traceparent] = traceparent;
        }

        var propriedades = new BasicProperties
        {
            MessageId = linha.Id.ToString(),
            CorrelationId = linha.CorrelationId.ToString(),
            Type = linha.Tipo,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Headers = cabecalhos,
        };

        await canal.BasicPublishAsync(
            Topologia.ExchangeDePedidos,
            rota.ChaveDeRoteamento,
            rota.Obrigatoria,
            propriedades,
            Encoding.UTF8.GetBytes(linha.Payload),
            cancellationToken);
    }

    private async Task<IChannel> ObterCanalAsync(CancellationToken cancellationToken)
    {
        var aberta = await conexao.ObterAsync(cancellationToken);

        // Conexão fechada é recuperação automática em andamento: ela mesma reabre o canal quando o broker voltar.
        if (!aberta.IsOpen)
        {
            throw new InvalidOperationException("Conexão com o RabbitMQ fechada, à espera da recuperação automática.");
        }

        if (_canal is { IsOpen: true })
        {
            return _canal;
        }

        // Com a conexão aberta, canal fechado é canal derrubado por erro, que a recuperação não refaz.
        if (_canal is not null)
        {
            await _canal.DisposeAsync();
        }

        _canal = await aberta.CreateChannelAsync(ComConfirmacao, cancellationToken);
        await topologia.DeclararAsync(_canal, cancellationToken);

        return _canal;
    }
}
