using System.Diagnostics;
using System.Text.Json.Nodes;
using Npgsql;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Mensageria;

[Collection(ColecaoDeBanco.Nome)]
public sealed class PublicadorDoOutboxTests(BancoFixture banco)
{
    // Obrigatório 2: CorrelationId = PedidoId e EventType = OrderCreated, nas propriedades e no corpo.
    [Fact]
    public async Task Publicador_envia_a_OrderCreated_com_CorrelationId_e_EventType_nas_propriedades_e_no_corpo()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        var fila = await canal.LigarFilaAsync(Topologia.PedidoCriado);
        await using var publicador = new PublicadorDeTeste(banco);

        Venda venda;
        string traceId;
        using (var atividade = new Activity("criar-pedido").Start())
        {
            traceId = atividade.TraceId.ToString();
            venda = await banco.GravarVendaAsync(Dados.NovaConta());
        }

        var messageId = await banco.MensagemOrderCreatedAsync(venda.Pedido.Id);
        await publicador.EsvaziarOutboxAsync();

        var mensagem = (await canal.RetirarTodasAsync(fila)).Where(m => m.MessageId == messageId.ToString()).ShouldHaveSingleItem();
        mensagem.RoutingKey.ShouldBe("pedido.criado");
        mensagem.CorrelationId.ShouldBe(venda.Pedido.Id.ToString());
        mensagem.Type.ShouldBe("OrderCreated");
        mensagem.ContentType.ShouldBe("application/json");
        mensagem.Persistente.ShouldBeTrue();
        mensagem.Cabecalho("conta_id").ShouldBe(venda.Conta.ToString());
        mensagem.Cabecalhos["versao"].ShouldBe(1);
        mensagem.Tentativas.ShouldBe(0);
        mensagem.Cabecalho("traceparent").ShouldNotBeNull().ShouldStartWith($"00-{traceId}-");

        var corpo = JsonNode.Parse(mensagem.Corpo).ShouldNotBeNull();
        corpo["event_type"].ShouldNotBeNull().GetValue<string>().ShouldBe("OrderCreated");
        corpo["correlation_id"].ShouldNotBeNull().GetValue<Guid>().ShouldBe(venda.Pedido.Id.Valor);
        corpo["pedido_id"].ShouldNotBeNull().GetValue<Guid>().ShouldBe(venda.Pedido.Id.Valor);
        corpo["conta_id"].ShouldNotBeNull().GetValue<Guid>().ShouldBe(venda.Conta.Valor);
        corpo["versao"].ShouldNotBeNull().GetValue<int>().ShouldBe(1);
        corpo["valor"].ShouldNotBeNull().GetValue<decimal>().ShouldBe(199.90m);
        corpo["data_criacao"].ShouldNotBeNull().GetValue<string>().ShouldBe("2026-12-17T14:32:05Z");
    }

    [Fact]
    public async Task Linha_publicada_fica_marcada_como_enviada_sem_tentativa_nem_erro()
    {
        await using var publicador = new PublicadorDeTeste(banco);
        await publicador.EsvaziarOutboxAsync();
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        var antes = DateTimeOffset.UtcNow;

        (await publicador.PublicarPendentesAsync()).ShouldBe(1);

        var linha = await LinhaDoOutboxAsync(await banco.MensagemOrderCreatedAsync(venda.Pedido.Id));
        linha.EnviadaEm.ShouldNotBeNull().ShouldBeGreaterThanOrEqualTo(antes.UtcDateTime.AddSeconds(-1));
        linha.Tentativas.ShouldBe(0);
        linha.UltimoErro.ShouldBeNull();
    }

    [Fact]
    public async Task Com_o_broker_fora_do_ar_a_linha_continua_pendente_com_as_tentativas_e_o_ultimo_erro_e_sai_quando_ele_volta()
    {
        await using var publicador = new PublicadorDeTeste(banco);
        await publicador.EsvaziarOutboxAsync();
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        var messageId = await banco.MensagemOrderCreatedAsync(venda.Pedido.Id);
        var foraDoAr = new OpcoesDoRabbitMq
        {
            Host = "127.0.0.1",
            Port = 1,
            Usuario = banco.Broker.Usuario,
            Senha = banco.Broker.Senha,
            EsperasDeRetry = BancoFixture.EsperasDeRetry,
        };

        await using (var semBroker = new PublicadorDeTeste(banco, foraDoAr))
        {
            (await semBroker.PublicarPendentesAsync()).ShouldBe(0);
            (await semBroker.PublicarPendentesAsync()).ShouldBe(0);
        }

        var pendente = await LinhaDoOutboxAsync(messageId);
        pendente.EnviadaEm.ShouldBeNull();
        pendente.Tentativas.ShouldBe(2);
        pendente.UltimoErro.ShouldNotBeNull().ShouldContain("Exception");
        pendente.UltimoErro.ShouldNotContain(banco.Broker.Senha);

        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        var fila = await canal.LigarFilaAsync(Topologia.PedidoCriado);
        (await publicador.PublicarPendentesAsync()).ShouldBe(1);

        (await canal.RetirarTodasAsync(fila)).ShouldHaveSingleItem().MessageId.ShouldBe(messageId.ToString());
        var enviada = await LinhaDoOutboxAsync(messageId);
        enviada.EnviadaEm.ShouldNotBeNull();
        enviada.Tentativas.ShouldBe(2);
    }

    [Fact]
    public async Task Duas_instancias_do_publicador_ao_mesmo_tempo_nunca_publicam_a_mesma_linha()
    {
        const int Quantidade = 60;
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await using var primeiro = new PublicadorDeTeste(banco);
        await using var segundo = new PublicadorDeTeste(banco);
        await primeiro.EsvaziarOutboxAsync();
        var fila = await canal.LigarFilaAsync(Topologia.PedidoCriado);

        var esperadas = new List<string>();
        for (var pedido = 0; pedido < Quantidade; pedido++)
        {
            var venda = await banco.GravarVendaAsync(Dados.NovaConta());
            esperadas.Add((await banco.MensagemOrderCreatedAsync(venda.Pedido.Id)).ToString());
        }

        var porCiclo = new List<int[]>();
        do
        {
            porCiclo.Add(await Task.WhenAll(primeiro.PublicarPendentesAsync(), segundo.PublicarPendentesAsync()));
        }
        while (porCiclo[^1].Sum() > 0);

        porCiclo.Sum(ciclo => ciclo.Sum()).ShouldBe(Quantidade);
        var publicadas = (await canal.RetirarTodasAsync(fila)).Select(mensagem => mensagem.MessageId).ToList();
        publicadas.ShouldBe(esperadas, ignoreOrder: true);
    }

    [Fact]
    public async Task Gauge_de_pendentes_mede_o_outbox_no_comeco_de_cada_ciclo_e_nada_antes_do_primeiro()
    {
        await using var publicador = new PublicadorDeTeste(banco);
        using var medicoes = new MedicoesCapturadas(publicador.Medidores);

        medicoes.LerObservaveis();
        medicoes.De(MetricasDaMensageria.MensagensPendentes).ShouldBeEmpty();

        await publicador.EsvaziarOutboxAsync();
        await banco.GravarVendaAsync(Dados.NovaConta());
        await banco.GravarVendaAsync(Dados.NovaConta());

        (await publicador.PublicarPendentesAsync()).ShouldBe(2);
        medicoes.LerObservaveis();
        medicoes.De(MetricasDaMensageria.MensagensPendentes)[^1].Valor.ShouldBe(2);

        (await publicador.PublicarPendentesAsync()).ShouldBe(0);
        medicoes.LerObservaveis();
        medicoes.De(MetricasDaMensageria.MensagensPendentes)[^1].Valor.ShouldBe(0);
    }

    private async Task<LinhaLida> LinhaDoOutboxAsync(Guid id)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        await using var comando = new NpgsqlCommand(
            "select enviada_em, tentativas, ultimo_erro from plataforma.outbox_mensagens where id = @id",
            conexao);
        comando.Parameters.AddWithValue("id", id);
        await using var leitor = await comando.ExecuteReaderAsync();
        (await leitor.ReadAsync()).ShouldBeTrue();

        return new LinhaLida(
            leitor.IsDBNull(0) ? null : leitor.GetDateTime(0),
            leitor.GetInt32(1),
            leitor.IsDBNull(2) ? null : leitor.GetString(2));
    }

    private sealed record LinhaLida(DateTime? EnviadaEm, int Tentativas, string? UltimoErro);
}
