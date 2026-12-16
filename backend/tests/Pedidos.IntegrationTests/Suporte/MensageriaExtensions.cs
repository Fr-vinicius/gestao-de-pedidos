using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Mensageria;
using RabbitMQ.Client;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Leituras do banco e mensagens prontas para os testes da mensageria, por fora da aplicação.</summary>
internal static class MensageriaExtensions
{
    // O mesmo formato do outbox: campos em snake_case e as datas como o .NET as escreve.
    private static readonly JsonSerializerOptions FormatoDoCorpo = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public static async Task<string> StatusDoPedidoAsync(this BancoFixture banco, PedidoId pedido)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.UmAsync<string>("select status from pedidos.pedidos where id = @id", ("id", pedido.Valor));
    }

    /// <summary>O histórico como "anterior>novo", na ordem dos status.</summary>
    public static async Task<List<string>> HistoricoDoPedidoAsync(this BancoFixture banco, PedidoId pedido)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.ListarAsync<string>(
            """
            select coalesce(status_anterior, '-') || '>' || status_novo
            from pedidos.historico_status_pedido
            where pedido_id = @id
            order by case status_novo when 'Pendente' then 1 when 'Processando' then 2 else 3 end
            """,
            ("id", pedido.Valor));
    }

    /// <summary>O id da linha do outbox com a OrderCreated do pedido: é o MessageId da mensagem.</summary>
    public static async Task<Guid> MensagemOrderCreatedAsync(this BancoFixture banco, PedidoId pedido)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.UmAsync<Guid>(
            "select id from plataforma.outbox_mensagens where correlation_id = @id and tipo = 'OrderCreated'",
            ("id", pedido.Valor));
    }

    public static async Task<long> VezesProcessadaAsync(this BancoFixture banco, Guid messageId)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.UmAsync<long>(
            "select count(*) from plataforma.mensagens_processadas where message_id = @id",
            ("id", messageId));
    }

    /// <summary>Uma OrderCreated como o publicador monta, para um pedido que nem precisa existir.</summary>
    public static (BasicProperties Propriedades, byte[] Corpo) OrderCreated(Guid messageId, PedidoId pedido, ContaId conta)
    {
        var propriedades = new BasicProperties
        {
            MessageId = messageId.ToString(),
            CorrelationId = pedido.ToString(),
            Type = Application.Pedidos.Integracao.OrderCreated.Tipo,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Headers = new Dictionary<string, object?>
            {
                [CabecalhosDaMensagem.ContaId] = conta.ToString(),
                [CabecalhosDaMensagem.Versao] = 1,
                [CabecalhosDaMensagem.Tentativas] = 0,
            },
        };
        var corpo = Encoding.UTF8.GetBytes(
            $$"""{"event_type":"{{Application.Pedidos.Integracao.OrderCreated.Tipo}}","correlation_id":"{{pedido}}","pedido_id":"{{pedido}}","conta_id":"{{conta}}","versao":1}""");

        return (propriedades, corpo);
    }

    /// <summary>
    /// Uma OrderStatusChanged como o publicador monta, com a conta no header e no corpo. O header pode
    /// levar outra conta, ou nenhuma, para o teste de mensagem que a API precisa descartar.
    /// </summary>
    public static (BasicProperties Propriedades, byte[] Corpo) OrderStatusChanged(
        Application.Pedidos.Integracao.OrderStatusChanged aviso,
        string? contaNoHeader)
    {
        var cabecalhos = new Dictionary<string, object?>
        {
            [CabecalhosDaMensagem.Versao] = aviso.Versao,
            [CabecalhosDaMensagem.Tentativas] = 0,
        };
        if (contaNoHeader is not null)
        {
            cabecalhos[CabecalhosDaMensagem.ContaId] = contaNoHeader;
        }

        var propriedades = new BasicProperties
        {
            MessageId = Guid.CreateVersion7().ToString(),
            CorrelationId = aviso.CorrelationId.ToString(),
            Type = aviso.EventType,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Headers = cabecalhos,
        };

        return (propriedades, JsonSerializer.SerializeToUtf8Bytes(aviso, FormatoDoCorpo));
    }

    /// <summary>Um aviso de Pendente para Processando de um pedido novo da conta, com a data em UTC.</summary>
    public static Application.Pedidos.Integracao.OrderStatusChanged NovoAviso(ContaId conta, DateTime? ocorridoEm = null) =>
        new(
            Guid.CreateVersion7(),
            conta.Valor,
            "Pendente",
            "Processando",
            ocorridoEm ?? DateTime.UtcNow,
            "Maria Souza",
            "Curso de Excel");

    /// <summary>Publica o aviso na exchange de pedidos, com a conta no header, como o publicador do outbox faz.</summary>
    public static Task PublicarAvisoAsync(this CanalDeTeste canal, Application.Pedidos.Integracao.OrderStatusChanged aviso) =>
        canal.PublicarAvisoAsync(aviso, aviso.ContaId.ToString());

    public static Task PublicarAvisoAsync(
        this CanalDeTeste canal,
        Application.Pedidos.Integracao.OrderStatusChanged aviso,
        string? contaNoHeader)
    {
        var (propriedades, corpo) = OrderStatusChanged(aviso, contaNoHeader);
        return canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.StatusAlterado, propriedades, corpo);
    }

    /// <summary>
    /// Sobe a API, se ainda não subiu, e espera a fila de avisos da instância estar ligada: aviso publicado
    /// antes disso não tem para onde ir.
    /// </summary>
    public static async Task EsperarFilaDaInstanciaAsync(this WebApplicationFactory<Program> api)
    {
        var consumidor = api.Services.GetRequiredService<ConsumidorDeStatus>();

        await Esperar.AteAsync("a fila de avisos da instância ligada", () => consumidor.Consumindo);
    }
}
