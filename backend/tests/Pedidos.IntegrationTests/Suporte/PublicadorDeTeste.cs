using System.Diagnostics.Metrics;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pedidos.Infrastructure.Mensageria;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Um publicador do outbox de verdade, fora da API, com o usuário pedidos_outbox. Roda um ciclo por
/// chamada, e cada instância tem a própria conexão com o broker, como duas instâncias da API.
/// </summary>
public sealed class PublicadorDeTeste : IAsyncDisposable
{
    private readonly FabricaDeMedidores _medidores = new();
    private readonly BancoDoOutbox _banco;
    private readonly ConexaoDoRabbitMq _conexao;
    private readonly PublicadorDoOutbox _publicador;

    public PublicadorDeTeste(BancoFixture banco, OpcoesDoRabbitMq? broker = null)
    {
        var opcoes = Options.Create(broker ?? banco.Broker);
        _banco = new BancoDoOutbox(banco.ConexaoDoPublicador);
        _conexao = new ConexaoDoRabbitMq(opcoes, new HostingEnvironment { ApplicationName = "Pedidos.Testes" });
        _publicador = new PublicadorDoOutbox(
            _banco,
            _conexao,
            new Topologia(opcoes),
            new MetricasDaMensageria(_medidores),
            TimeProvider.System,
            NullLogger<PublicadorDoOutbox>.Instance);
    }

    /// <summary>A fábrica das métricas deste publicador: as medidas dele não se misturam com as de outro.</summary>
    public IMeterFactory Medidores => _medidores;

    public Task<int> PublicarPendentesAsync() => _publicador.PublicarPendentesAsync(CancellationToken.None);

    /// <summary>
    /// Publica tudo o que outros testes deixaram pendente no outbox, para o teste que vem depois só
    /// encontrar as próprias mensagens.
    /// </summary>
    public async Task EsvaziarOutboxAsync()
    {
        while (await PublicarPendentesAsync() > 0)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        _publicador.Dispose();
        await _conexao.DisposeAsync();
        await _banco.DisposeAsync();
        _medidores.Dispose();
    }
}
