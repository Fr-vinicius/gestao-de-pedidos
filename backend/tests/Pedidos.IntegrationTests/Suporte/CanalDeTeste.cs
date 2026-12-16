using Microsoft.Extensions.Options;
using Pedidos.Infrastructure.Mensageria;
using RabbitMQ.Client;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Conexão própria dos testes com o broker, para olhar as filas e pôr mensagens nelas por fora da
/// aplicação. Ao abrir, declara a mesma topologia que a aplicação declara.
/// </summary>
public sealed class CanalDeTeste : IAsyncDisposable
{
    private readonly IConnection _conexao;
    private readonly IChannel _canal;

    private CanalDeTeste(IConnection conexao, IChannel canal)
    {
        _conexao = conexao;
        _canal = canal;
    }

    public static async Task<CanalDeTeste> AbrirAsync(OpcoesDoRabbitMq broker)
    {
        var fabrica = new ConnectionFactory
        {
            HostName = broker.Host,
            Port = broker.Port,
            UserName = broker.Usuario,
            Password = broker.Senha,
        };
        var conexao = await fabrica.CreateConnectionAsync();
        var canal = await conexao.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));
        await new Topologia(Options.Create(broker)).DeclararAsync(canal, CancellationToken.None);

        return new CanalDeTeste(conexao, canal);
    }

    public async Task<uint> ContarAsync(string fila) => (await _canal.QueueDeclarePassiveAsync(fila)).MessageCount;

    public Task EsvaziarAsync(string fila) => _canal.QueuePurgeAsync(fila);

    /// <summary>Tira da fila, uma a uma, todas as mensagens prontas.</summary>
    public async Task<List<MensagemOuvida>> RetirarTodasAsync(string fila)
    {
        var mensagens = new List<MensagemOuvida>();
        while (await _canal.BasicGetAsync(fila, autoAck: true) is { } entrega)
        {
            mensagens.Add(MensagemOuvida.De(entrega.RoutingKey, entrega.BasicProperties, entrega.Body));
        }

        return mensagens;
    }

    /// <summary>
    /// Uma fila só do teste, ligada à exchange de pedidos: recebe uma cópia de cada mensagem publicada
    /// com a chave. Com publisher confirm, a cópia já está nela quando a publicação termina.
    /// </summary>
    public async Task<string> LigarFilaAsync(string chaveDeRoteamento)
    {
        var fila = await _canal.QueueDeclareAsync(string.Empty, durable: false, exclusive: true, autoDelete: true);
        await _canal.QueueBindAsync(fila.QueueName, Topologia.ExchangeDePedidos, chaveDeRoteamento);

        return fila.QueueName;
    }

    /// <summary>
    /// Deixa a fila do worker só com o que o teste publicar: o outbox que outros testes deixaram
    /// pendente é publicado, e a fila é esvaziada.
    /// </summary>
    public async Task PrepararFilaDoWorkerAsync(BancoFixture banco)
    {
        await using (var publicador = new PublicadorDeTeste(banco))
        {
            await publicador.EsvaziarOutboxAsync();
        }

        await EsvaziarAsync(Topologia.FilaDeProcessamento);
    }

    public async Task PublicarAsync(string exchange, string chaveDeRoteamento, BasicProperties propriedades, byte[] corpo) =>
        await _canal.BasicPublishAsync(exchange, chaveDeRoteamento, mandatory: true, propriedades, corpo);

    public async ValueTask DisposeAsync()
    {
        await _canal.DisposeAsync();
        await _conexao.DisposeAsync();
    }
}
