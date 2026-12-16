using Microsoft.Extensions.Options;
using Pedidos.Application.Pedidos.Integracao;
using RabbitMQ.Client;

namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// As exchanges, as filas e as ligações do broker, declaradas pela própria aplicação ao abrir um canal.
/// Declarar de novo o que já existe com os mesmos argumentos não muda nada: a subida repetida é segura.
/// </summary>
public sealed class Topologia(IOptions<OpcoesDoRabbitMq> opcoes)
{
    public const string ExchangeDePedidos = "pedidos";
    public const string ExchangeDeDeadLetter = "pedidos.dlx";
    public const string FilaDeProcessamento = "pedidos.processamento";
    public const string FilaDeDeadLetter = "pedidos.processamento.dlq";
    public const string PedidoCriado = "pedido.criado";
    public const string StatusAlterado = "pedido.status_alterado";

    // Sem exchange, a mensagem vai direto para a fila de mesmo nome.
    public const string ExchangePadrao = "";

    public static readonly IReadOnlyList<TimeSpan> EsperasPadraoDeRetry =
        [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(45)];

    /// <summary>Uma fila por tentativa, cada uma com uma espera maior. Depois da última, a mensagem vai para a DLQ.</summary>
    public static readonly IReadOnlyList<string> FilasDeRetry =
    [
        "pedidos.processamento.retry.5s",
        "pedidos.processamento.retry.15s",
        "pedidos.processamento.retry.45s",
    ];

    public static RotaDaMensagem RotaDe(string tipo) => tipo switch
    {
        // Pedido criado precisa chegar à fila do worker. A mudança de status é aviso para quem estiver ouvindo.
        OrderCreated.Tipo => new RotaDaMensagem(PedidoCriado, Obrigatoria: true),
        OrderStatusChanged.Tipo => new RotaDaMensagem(StatusAlterado, Obrigatoria: false),
        _ => throw new InvalidOperationException($"Mensagem sem rota no broker: {tipo}."),
    };

    public async Task DeclararAsync(IChannel canal, CancellationToken cancellationToken)
    {
        var esperas = opcoes.Value.EsperasDeRetry;

        await canal.ExchangeDeclareAsync(ExchangeDePedidos, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
        await canal.ExchangeDeclareAsync(ExchangeDeDeadLetter, ExchangeType.Fanout, durable: true, cancellationToken: cancellationToken);

        // A DLQ também recebe o que a própria fila descartar: as filas quorum desistem de uma mensagem
        // depois de muitas entregas sem confirmação, e sem dead-letter ela se perderia.
        await canal.QueueDeclareAsync(
            FilaDeProcessamento,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum",
                ["x-dead-letter-exchange"] = ExchangeDeDeadLetter,
            },
            cancellationToken: cancellationToken);
        await canal.QueueBindAsync(FilaDeProcessamento, ExchangeDePedidos, PedidoCriado, cancellationToken: cancellationToken);

        // O tempo é da fila, e não da mensagem: com tempo por mensagem, uma mensagem de espera longa
        // seguraria as de espera curta atrás dela.
        for (var tentativa = 0; tentativa < FilasDeRetry.Count; tentativa++)
        {
            await canal.QueueDeclareAsync(
                FilasDeRetry[tentativa],
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: new Dictionary<string, object?>
                {
                    ["x-message-ttl"] = (int)esperas[tentativa].TotalMilliseconds,
                    ["x-dead-letter-exchange"] = ExchangePadrao,
                    ["x-dead-letter-routing-key"] = FilaDeProcessamento,
                },
                cancellationToken: cancellationToken);
        }

        await canal.QueueDeclareAsync(
            FilaDeDeadLetter,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);
        await canal.QueueBindAsync(FilaDeDeadLetter, ExchangeDeDeadLetter, string.Empty, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// A fila dos avisos de status de uma instância da API, ligada a pedido.status_alterado. Cada instância
    /// tem a sua e recebe todos os avisos, para entregar às telas que ela mesma segura. O nome é dado pelo
    /// broker, e a fila some com a conexão: quando o broker volta, a recuperação automática do cliente
    /// declara outra, liga de novo e religa o consumidor nela.
    /// </summary>
    public static async Task<string> DeclararFilaDaInstanciaAsync(IChannel canal, CancellationToken cancellationToken)
    {
        var fila = await canal.QueueDeclareAsync(
            string.Empty,
            durable: false,
            exclusive: true,
            autoDelete: true,
            arguments: null,
            cancellationToken: cancellationToken);
        await canal.QueueBindAsync(fila.QueueName, ExchangeDePedidos, StatusAlterado, cancellationToken: cancellationToken);

        return fila.QueueName;
    }
}
