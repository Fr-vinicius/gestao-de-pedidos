using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using Testcontainers.RabbitMq;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// O broker está pronto quando aceita uma conexão AMQP agora, pela porta publicada no host, como a
/// aplicação vai se conectar.
/// </summary>
/// <remarks>
/// A espera padrão do contêiner procura "Server startup complete" no log a partir do segundo em que ele
/// parou. Num reinício logo depois da subida, ela acha a linha da subida anterior, dá o broker por pronto
/// ainda no boot, e a primeira conexão falha com "connection.start was never received". Conferir pelo
/// rabbitmq-diagnostics também não serve: rodado antes do servidor, ele cria o cookie do Erlang com o
/// dono errado e derruba o boot.
/// </remarks>
internal sealed class BrokerAceitaConexao(string usuario, string senha) : IWaitUntil
{
    private static readonly TimeSpan PrazoDeCadaTentativa = TimeSpan.FromSeconds(2);

    public async Task<bool> UntilAsync(IContainer container)
    {
        var fabrica = new ConnectionFactory
        {
            HostName = container.Hostname,
            Port = container.GetMappedPublicPort(RabbitMqBuilder.RabbitMqPort),
            UserName = usuario,
            Password = senha,
            RequestedConnectionTimeout = PrazoDeCadaTentativa,
            HandshakeContinuationTimeout = PrazoDeCadaTentativa,
        };

        try
        {
            await using var conexao = await fabrica.CreateConnectionAsync();
            return true;
        }
        catch (BrokerUnreachableException)
        {
            return false;
        }
    }
}
