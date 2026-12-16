using Pedidos.Domain.Comum;
using Pedidos.GoldenTests.Formato;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.GoldenTests.Mensageria;

/// <summary>
/// Um pedido do POST até o Finalizado, com Postgres, RabbitMQ, publicador do outbox e worker de verdade:
/// o detalhe com o histórico na ordem dos status e as três mensagens publicadas, com as propriedades
/// AMQP, os headers e o corpo.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class HistoricoDoPedidoGoldenTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Pedidos = ApiDePedidosExtensions.Pedidos;

    [Fact]
    public async Task Pedido_criado_processado_e_finalizado()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.PrepararFilaDoWorkerAsync(banco);
        var criados = await canal.LigarFilaAsync(Topologia.PedidoCriado);
        var avisos = await canal.LigarFilaAsync(Topologia.StatusAlterado);
        await using var publicador = new PublicadorDeTeste(banco);
        await using var api = fabrica.ComRelogio(RelogioDaApi.NovoRelogio());
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var pedido = new PedidoId((await cliente.CriarPedidoEmTextoAsync(sessao)).Id());
        await publicador.EsvaziarOutboxAsync();

        // O worker recebe a mensagem um segundo depois da criação e só sai de Processando quando o teste
        // anda os 5 segundos da espera.
        var relogioDoWorker = new RelogioDoWorker(RelogioDaApi.Inicio + TimeSpan.FromSeconds(1));
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, relogioDoWorker);
        await Esperar.AteAsync("a espera do processamento começar", () => relogioDoWorker.EsperasComecadas == 1);
        relogioDoWorker.Advance(RelogioDoWorker.EsperaDoProcessamento);
        await Esperar.AteAsync("o pedido em Finalizado", async () => await banco.StatusDoPedidoAsync(pedido) == "Finalizado");
        await publicador.EsvaziarOutboxAsync();

        using var detalhe = await cliente.ObterAsync($"{Pedidos}/{pedido}", sessao.AccessToken);
        var orderCreated = (await canal.RetirarTodasAsync(criados)).ShouldHaveSingleItem();
        var orderStatusChanged = await canal.RetirarTodasAsync(avisos);

        await Verify(new
        {
            detalhe = await detalhe.GravarAsync(),
            mensagens = new[] { orderCreated }.Concat(orderStatusChanged).Select(mensagem => mensagem.Gravar()),
        });
    }
}
