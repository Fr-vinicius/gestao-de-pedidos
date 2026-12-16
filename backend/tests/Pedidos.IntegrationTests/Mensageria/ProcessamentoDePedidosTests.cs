using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Mensageria;

/// <summary>
/// O caminho inteiro, com Postgres e RabbitMQ de verdade: outbox, publicador, fila, worker e as duas
/// transições. O relógio do worker é falso e anda 5 segundos a cada consulta: nenhum teste espera os
/// 5 segundos de verdade.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ProcessamentoDePedidosTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(5);

    // Obrigatório 3, pela API: o publicador roda dentro dela, como no compose.
    [Fact]
    public async Task Pedido_criado_pela_API_chega_a_finalizado_passando_por_processando_com_o_historico_completo()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.PrepararFilaDoWorkerAsync(banco);
        var avisos = await canal.LigarFilaAsync(Topologia.StatusAlterado);
        await using var api = fabrica.ComPublicador();
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var criado = await cliente.CriarPedidoEmTextoAsync(sessao);
        var pedido = new PedidoId(criado.Id());
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, relogio);

        await Esperar.AteAsync(
            "o pedido em Finalizado",
            async () => await banco.StatusDoPedidoAsync(pedido) == "Finalizado",
            aCadaVolta: () => relogio.Advance(Espera));

        using var resposta = await cliente.ObterAsync($"{ApiDePedidosExtensions.Pedidos}/{pedido}", sessao.AccessToken);
        var detalhe = await resposta.LerJsonAsync();
        detalhe.GetProperty("status").GetString().ShouldBe("Finalizado");
        var historico = detalhe.GetProperty("historico").EnumerateArray().ToList();
        historico.Select(Transicao).ShouldBe(["->Pendente", "Pendente>Processando", "Processando>Finalizado"]);
        var processando = historico[1].GetProperty("ocorrido_em").GetDateTimeOffset();
        var finalizado = historico[2].GetProperty("ocorrido_em").GetDateTimeOffset();
        (finalizado - processando).ShouldBeGreaterThanOrEqualTo(Espera);

        var messageId = await banco.MensagemOrderCreatedAsync(pedido);
        (await banco.VezesProcessadaAsync(messageId)).ShouldBe(1);

        // As duas mudanças de status também saem pelo outbox, publicadas pela API.
        var ouvidas = new List<MensagemOuvida>();
        await Esperar.AteAsync("as duas OrderStatusChanged do pedido", async () =>
        {
            ouvidas.AddRange(await canal.RetirarTodasAsync(avisos));
            return ouvidas.Count(mensagem => mensagem.CorrelationId == pedido.ToString()) == 2;
        });
        var doPedido = ouvidas.Where(mensagem => mensagem.CorrelationId == pedido.ToString()).ToList();
        doPedido.ShouldAllBe(mensagem => mensagem.Type == "OrderStatusChanged" && mensagem.RoutingKey == "pedido.status_alterado");
        doPedido.Select(mensagem => StatusNovo(mensagem.Corpo)).ShouldBe(["Processando", "Finalizado"], ignoreOrder: true);
    }

    // Obrigatório 4: a mesma mensagem duas vezes, como quando o publicador cai depois de publicar e antes de marcar.
    [Fact]
    public async Task A_mesma_mensagem_entregue_duas_vezes_nao_duplica_transicao_nem_historico()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.PrepararFilaDoWorkerAsync(banco);
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        var messageId = await banco.MensagemOrderCreatedAsync(venda.Pedido.Id);
        await using var publicador = new PublicadorDeTeste(banco);

        (await publicador.PublicarPendentesAsync()).ShouldBe(1);
        await MarcarComoNaoEnviadaAsync(messageId);
        (await publicador.PublicarPendentesAsync()).ShouldBe(1);
        (await canal.ContarAsync(Topologia.FilaDeProcessamento)).ShouldBe(2u);

        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, relogio);
        await Esperar.AteAsync(
            "as duas entregas resolvidas",
            () => worker.LogsDaMensagem(messageId).Count(linha => linha.Contains(": Concluido.") || linha.Contains(": JaProcessada.")) == 2,
            aCadaVolta: () => relogio.Advance(Espera));

        worker.LogsDaMensagem(messageId).Count(linha => linha.Contains(": Concluido.")).ShouldBe(1);
        (await banco.StatusDoPedidoAsync(venda.Pedido.Id)).ShouldBe("Finalizado");
        (await banco.HistoricoDoPedidoAsync(venda.Pedido.Id))
            .ShouldBe(["->Pendente", "Pendente>Processando", "Processando>Finalizado"]);
        (await banco.VezesProcessadaAsync(messageId)).ShouldBe(1);
        (await MudancasDeStatusNoOutboxAsync(venda.Pedido.Id)).ShouldBe(2);
    }

    // Obrigatório 5: o worker cai durante a espera de 5 segundos, e outro termina o trabalho.
    [Fact]
    public async Task Worker_interrompido_durante_a_espera_e_retomado_e_o_pedido_termina_finalizado()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.PrepararFilaDoWorkerAsync(banco);
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        var messageId = await banco.MensagemOrderCreatedAsync(venda.Pedido.Id);
        await using (var publicador = new PublicadorDeTeste(banco))
        {
            (await publicador.PublicarPendentesAsync()).ShouldBe(1);
        }

        // O relógio do primeiro worker não anda: ele fica parado na espera até ser derrubado.
        await using (var primeiro = await WorkerDeTeste.IniciarAsync(banco, new FakeTimeProvider(DateTimeOffset.UtcNow)))
        {
            await Esperar.AteAsync(
                "o pedido em Processando",
                async () => await banco.StatusDoPedidoAsync(venda.Pedido.Id) == "Processando");
            await primeiro.PararAsync();
            primeiro.LogsDaMensagem(messageId).ShouldContain(linha => linha.Contains("interrompida pela parada do worker"));
        }

        (await banco.StatusDoPedidoAsync(venda.Pedido.Id)).ShouldBe("Processando");
        (await banco.VezesProcessadaAsync(messageId)).ShouldBe(0);

        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var segundo = await WorkerDeTeste.IniciarAsync(banco, relogio);
        await Esperar.AteAsync(
            "o pedido em Finalizado",
            async () => await banco.StatusDoPedidoAsync(venda.Pedido.Id) == "Finalizado",
            aCadaVolta: () => relogio.Advance(Espera));

        (await banco.HistoricoDoPedidoAsync(venda.Pedido.Id))
            .ShouldBe(["->Pendente", "Pendente>Processando", "Processando>Finalizado"]);
        (await banco.VezesProcessadaAsync(messageId)).ShouldBe(1);
        (await MudancasDeStatusNoOutboxAsync(venda.Pedido.Id)).ShouldBe(2);
    }

    private static string Transicao(JsonElement linha) =>
        $"{(linha.GetProperty("status_anterior").ValueKind == JsonValueKind.Null ? "-" : linha.GetProperty("status_anterior").GetString())}>{linha.GetProperty("status_novo").GetString()}";

    private static string? StatusNovo(string corpo) =>
        JsonNode.Parse(corpo).ShouldNotBeNull()["status_novo"].ShouldNotBeNull().GetValue<string>();

    private async Task MarcarComoNaoEnviadaAsync(Guid messageId)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        await conexao.ExecutarAsync(
            "update plataforma.outbox_mensagens set enviada_em = null where id = @id",
            ("id", messageId));
    }

    private async Task<long> MudancasDeStatusNoOutboxAsync(PedidoId pedido)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        return await conexao.UmAsync<long>(
            "select count(*) from plataforma.outbox_mensagens where correlation_id = @id and tipo = 'OrderStatusChanged'",
            ("id", pedido.Valor));
    }
}
