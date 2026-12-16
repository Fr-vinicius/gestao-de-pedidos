using System.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Application.Comum;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Mensageria;

/// <summary>
/// O trace atravessa o banco e a fila: a publicação é filha do traceparent guardado no outbox, leva o
/// próprio span no header, e o consumo, no worker e na API, é filho do span do header. Os spans são
/// ouvidos em memória: nenhum exportador entra no teste.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class RastreamentoDaMensageriaTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan Espera = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task Publicacao_e_filha_do_traceparent_do_outbox_e_poe_o_proprio_span_no_header()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        var fila = await canal.LigarFilaAsync(Topologia.PedidoCriado);
        await using var publicador = new PublicadorDeTeste(banco);
        await publicador.EsvaziarOutboxAsync();
        using var spans = new SpansCapturados(RastreamentoDaMensageria.Fonte);

        Venda venda;
        ActivityContext requisicao;
        using (var atividade = new Activity("POST /orders").Start())
        {
            requisicao = atividade.Context;
            venda = await banco.GravarVendaAsync(Dados.NovaConta());
        }

        var messageId = await banco.MensagemOrderCreatedAsync(venda.Pedido.Id);
        await publicador.EsvaziarOutboxAsync();

        var publicacao = spans.DoTrace(requisicao.TraceId).ShouldHaveSingleItem();
        publicacao.DisplayName.ShouldBe("publicar OrderCreated");
        publicacao.Kind.ShouldBe(ActivityKind.Producer);
        publicacao.ParentSpanId.ShouldBe(requisicao.SpanId);
        publicacao.GetTagItem("messaging.message.id").ShouldBe(messageId.ToString());
        publicacao.GetTagItem(Rastreamento.ContaId).ShouldBe(venda.Conta.ToString());
        publicacao.GetTagItem(Rastreamento.PedidoId).ShouldBe(venda.Pedido.Id.ToString());

        var mensagem = (await canal.RetirarTodasAsync(fila)).Single(m => m.MessageId == messageId.ToString());
        mensagem.Cabecalho(CabecalhosDaMensagem.Traceparent).ShouldBe(publicacao.Id);
    }

    [Fact]
    public async Task Consumo_no_worker_e_filho_do_span_do_header_e_as_tres_etapas_sao_filhas_do_consumo()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.PrepararFilaDoWorkerAsync(banco);
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        using var spans = new SpansCapturados(RastreamentoDaMensageria.Fonte, Rastreamento.Fonte);
        var publicacao = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
        var (propriedades, corpo) = MensageriaExtensions.OrderCreated(Guid.CreateVersion7(), venda.Pedido.Id, venda.Conta);
        propriedades.Headers.ShouldNotBeNull()[CabecalhosDaMensagem.Traceparent] = $"00-{publicacao.TraceId}-{publicacao.SpanId}-01";
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, relogio);

        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.PedidoCriado, propriedades, corpo);

        await Esperar.AteAsync(
            "o span de consumo terminado",
            () => spans.DoTrace(publicacao.TraceId).Any(span => span.Source.Name == RastreamentoDaMensageria.Fonte),
            aCadaVolta: () => relogio.Advance(Espera));
        (await banco.StatusDoPedidoAsync(venda.Pedido.Id)).ShouldBe("Finalizado");

        var doTrace = spans.DoTrace(publicacao.TraceId);
        var consumo = doTrace.Single(span => span.Source.Name == RastreamentoDaMensageria.Fonte);
        consumo.DisplayName.ShouldBe("consumir OrderCreated");
        consumo.Kind.ShouldBe(ActivityKind.Consumer);
        consumo.ParentSpanId.ShouldBe(publicacao.SpanId);
        consumo.Status.ShouldBe(ActivityStatusCode.Unset);
        consumo.GetTagItem(Rastreamento.ContaId).ShouldBe(venda.Conta.ToString());
        consumo.GetTagItem(Rastreamento.PedidoId).ShouldBe(venda.Pedido.Id.ToString());

        var etapas = doTrace.Where(span => span.Source.Name == Rastreamento.Fonte).ToList();
        etapas.Select(span => span.DisplayName).ShouldBe(["iniciar processamento", "esperar processamento", "finalizar pedido"]);
        etapas.ShouldAllBe(span => span.ParentSpanId == consumo.SpanId);
    }

    [Fact]
    public async Task Consumo_do_aviso_na_API_e_filho_do_span_do_header()
    {
        await fabrica.EsperarFilaDaInstanciaAsync();
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        using var spans = new SpansCapturados(RastreamentoDaMensageria.Fonte);
        var publicacao = new ActivityContext(ActivityTraceId.CreateRandom(), ActivitySpanId.CreateRandom(), ActivityTraceFlags.Recorded);
        var aviso = MensageriaExtensions.NovoAviso(Dados.NovaConta());
        var (propriedades, corpo) = MensageriaExtensions.OrderStatusChanged(aviso, aviso.ContaId.ToString());
        propriedades.Headers.ShouldNotBeNull()[CabecalhosDaMensagem.Traceparent] = $"00-{publicacao.TraceId}-{publicacao.SpanId}-01";

        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.StatusAlterado, propriedades, corpo);

        await Esperar.AteAsync("o span de consumo do aviso", () => spans.DoTrace(publicacao.TraceId).Count > 0);
        var consumo = spans.DoTrace(publicacao.TraceId).ShouldHaveSingleItem();
        consumo.DisplayName.ShouldBe("consumir OrderStatusChanged");
        consumo.Kind.ShouldBe(ActivityKind.Consumer);
        consumo.ParentSpanId.ShouldBe(publicacao.SpanId);
        consumo.GetTagItem(Rastreamento.ContaId).ShouldBe(aviso.ContaId.ToString());
        consumo.GetTagItem(Rastreamento.PedidoId).ShouldBe(aviso.PedidoId.ToString());
    }
}
