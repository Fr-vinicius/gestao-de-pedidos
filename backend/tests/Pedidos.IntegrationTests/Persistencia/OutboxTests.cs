using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Persistencia;

[Collection(ColecaoDeBanco.Nome)]
public sealed class OutboxTests(BancoFixture banco)
{
    private static readonly DateTimeOffset UmSegundoDepois = Dados.Agora.AddSeconds(1);

    [Fact]
    public async Task Criar_pedido_grava_pedido_historico_e_mensagem_na_mesma_transacao()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var transacoes = await conexao.ListarAsync<string>(
            """
            select xmin::text from pedidos.pedidos where id = @pedido
            union
            select xmin::text from pedidos.historico_status_pedido where pedido_id = @pedido
            union
            select xmin::text from plataforma.outbox_mensagens where correlation_id = @pedido
            """,
            ("pedido", venda.Pedido.Id.Valor));
        var linhas = await conexao.UmAsync<long>(
            """
            select (select count(*) from pedidos.pedidos where id = @pedido)
                 + (select count(*) from pedidos.historico_status_pedido where pedido_id = @pedido)
                 + (select count(*) from plataforma.outbox_mensagens where correlation_id = @pedido)
            """,
            ("pedido", venda.Pedido.Id.Valor));

        linhas.ShouldBe(3);
        transacoes.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Criar_pedido_grava_a_mensagem_OrderCreated_com_o_corpo_do_contrato()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta);
        var produto = Dados.Produto(conta);
        var pedido = Dados.Pedido(conta, cliente, produto, valor: 199.90m);
        var relogio = new FakeTimeProvider(UmSegundoDepois);

        await using (var sessao = banco.AbrirSessao(conta, relogio: relogio))
        {
            sessao.Contexto.AddRange(cliente, produto, pedido);
            await sessao.Contexto.SaveChangesAsync();
        }

        var mensagem = (await MensagensDoPedidoAsync(pedido.Id)).ShouldHaveSingleItem();
        mensagem.Id.Version.ShouldBe(7);
        mensagem.Tipo.ShouldBe("OrderCreated");
        mensagem.Versao.ShouldBe(1);
        mensagem.CorrelationId.ShouldBe(pedido.Id.Valor);
        mensagem.ContaId.ShouldBe(conta.Valor);
        mensagem.Traceparent.ShouldBeNull();
        mensagem.CriadaEm.ShouldBe(UmSegundoDepois.UtcDateTime);
        mensagem.EnviadaEm.ShouldBeNull();
        mensagem.Tentativas.ShouldBe(0);
        mensagem.Payload.ShouldContain("\"valor\": 199.90");
        DeveSerOMesmoJson(
            mensagem.Payload,
            $$"""
            {
              "event_type": "OrderCreated",
              "correlation_id": "{{pedido.Id}}",
              "versao": 1,
              "pedido_id": "{{pedido.Id}}",
              "conta_id": "{{conta}}",
              "valor": 199.90,
              "data_criacao": "2026-12-17T14:32:05Z"
            }
            """);
    }

    [Fact]
    public async Task Mudar_o_status_grava_a_mensagem_OrderStatusChanged_com_o_corpo_do_contrato()
    {
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        await using (var sessao = banco.AbrirSessao(venda.Conta))
        {
            var pedido = await sessao.Contexto.Pedidos.SingleAsync(p => p.Id == venda.Pedido.Id);
            pedido.IniciarProcessamento(UmSegundoDepois);
            await sessao.Contexto.SaveChangesAsync();
        }

        var mensagens = await MensagensDoPedidoAsync(venda.Pedido.Id);
        mensagens.Select(mensagem => mensagem.Tipo).ShouldBe(["OrderCreated", "OrderStatusChanged"], ignoreOrder: true);
        var mensagem = mensagens.Single(m => m.Tipo == "OrderStatusChanged");
        mensagem.Versao.ShouldBe(1);
        mensagem.CorrelationId.ShouldBe(venda.Pedido.Id.Valor);
        mensagem.ContaId.ShouldBe(venda.Conta.Valor);
        DeveSerOMesmoJson(
            mensagem.Payload,
            $$"""
            {
              "event_type": "OrderStatusChanged",
              "correlation_id": "{{venda.Pedido.Id}}",
              "versao": 1,
              "pedido_id": "{{venda.Pedido.Id}}",
              "conta_id": "{{venda.Conta}}",
              "status_anterior": "Pendente",
              "status_novo": "Processando",
              "ocorrido_em": "2026-12-17T14:32:06Z",
              "cliente_nome": "Maria Souza",
              "produto_nome": "Curso de Excel"
            }
            """);
    }

    [Fact]
    public async Task Depois_de_gravar_os_eventos_do_agregado_ficam_vazios_e_nao_viram_mensagem_de_novo()
    {
        var conta = Dados.NovaConta();
        var cliente = Dados.Cliente(conta);
        var produto = Dados.Produto(conta);
        var pedido = Dados.Pedido(conta, cliente, produto);

        await using (var sessao = banco.AbrirSessao(conta))
        {
            sessao.Contexto.AddRange(cliente, produto, pedido);
            await sessao.Contexto.SaveChangesAsync();
            pedido.Eventos.ShouldBeEmpty();

            await sessao.Contexto.SaveChangesAsync();
        }

        (await MensagensDoPedidoAsync(pedido.Id)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Se_a_gravacao_falha_nada_fica_no_outbox()
    {
        var conta = Dados.NovaConta();
        var clienteQueNaoFoiGravado = Dados.Cliente(conta);
        var produto = Dados.Produto(conta);
        var pedido = Dados.Pedido(conta, clienteQueNaoFoiGravado, produto);

        await using (var sessao = banco.AbrirSessao(conta))
        {
            sessao.Contexto.AddRange(produto, pedido);
            // O pedido aponta para um cliente que não existe. A falha chega no commit, com a mensagem já inserida.
            var erro = await Should.ThrowAsync<PostgresException>(() => sessao.Contexto.SaveChangesAsync());
            erro.SqlState.ShouldBe(PostgresErrorCodes.ForeignKeyViolation);
        }

        (await MensagensDoPedidoAsync(pedido.Id)).ShouldBeEmpty();
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        (await conexao.UmAsync<long>("select count(*) from pedidos.pedidos where id = @id", ("id", pedido.Id.Valor)))
            .ShouldBe(0);
    }

    [Fact]
    public async Task Mensagem_leva_o_traceparent_da_atividade_em_andamento()
    {
        using var atividade = new Activity("criar-pedido").Start();

        var venda = await banco.GravarVendaAsync(Dados.NovaConta());

        var mensagem = (await MensagensDoPedidoAsync(venda.Pedido.Id)).ShouldHaveSingleItem();
        mensagem.Traceparent.ShouldNotBeNull().ShouldStartWith($"00-{atividade.TraceId}-");
    }

    // Lidas com o usuário do publicador, que é quem vai consumir esta tabela.
    private async Task<List<MensagemLida>> MensagensDoPedidoAsync(PedidoId pedido)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoPublicador);
        await using var comando = new NpgsqlCommand(
            """
            select id, tipo, versao, correlation_id, conta_id, payload::text, traceparent, criada_em, enviada_em, tentativas
            from plataforma.outbox_mensagens
            where correlation_id = @pedido
            """,
            conexao);
        comando.Parameters.AddWithValue("pedido", pedido.Valor);

        var mensagens = new List<MensagemLida>();
        await using var leitor = await comando.ExecuteReaderAsync();
        while (await leitor.ReadAsync())
        {
            mensagens.Add(new MensagemLida(
                leitor.GetGuid(0),
                leitor.GetString(1),
                leitor.GetInt32(2),
                leitor.GetGuid(3),
                leitor.GetGuid(4),
                leitor.GetString(5),
                leitor.IsDBNull(6) ? null : leitor.GetString(6),
                leitor.GetDateTime(7),
                leitor.IsDBNull(8) ? null : leitor.GetDateTime(8),
                leitor.GetInt32(9)));
        }

        return mensagens;
    }

    private static void DeveSerOMesmoJson(string recebido, string esperado) =>
        JsonNode.DeepEquals(JsonNode.Parse(recebido), JsonNode.Parse(esperado)).ShouldBeTrue(recebido);

    private sealed record MensagemLida(
        Guid Id,
        string Tipo,
        int Versao,
        Guid CorrelationId,
        Guid ContaId,
        string Payload,
        string? Traceparent,
        DateTime CriadaEm,
        DateTime? EnviadaEm,
        int Tentativas);
}
