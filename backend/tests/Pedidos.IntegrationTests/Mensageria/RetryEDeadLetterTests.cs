using Microsoft.Extensions.Time.Testing;
using Pedidos.Domain.Comum;
using Pedidos.Infrastructure.Mensageria;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Mensageria;

/// <summary>
/// O destino de cada falha. As filas de retry deste broker esperam milissegundos (ver
/// <see cref="BancoFixture.EsperasDeRetry"/>), mas o caminho é o mesmo das esperas de 5, 15 e 45 segundos.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class RetryEDeadLetterTests(BancoFixture banco)
{
    // Porta onde ninguém escuta: toda tentativa de processar falha na conexão com o banco.
    private const string BancoForaDoAr = "Host=127.0.0.1;Port=1;Database=pedidos;Username=pedidos_app;Password=fora;Timeout=2";

    // Obrigatório 6.
    [Fact]
    public async Task Mensagem_que_falha_sempre_passa_pelas_tres_filas_de_retry_e_vai_para_a_DLQ()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.EsvaziarAsync(Topologia.FilaDeProcessamento);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, new FakeTimeProvider(DateTimeOffset.UtcNow), conexaoDoBanco: BancoForaDoAr);
        using var medicoes = new MedicoesCapturadas(worker.Medidores);
        var messageId = Guid.CreateVersion7();
        var pedido = new PedidoId(Guid.CreateVersion7());
        var (propriedades, corpo) = MensageriaExtensions.OrderCreated(messageId, pedido, Dados.NovaConta());

        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.PedidoCriado, propriedades, corpo);

        var morta = await EsperarNaDlqAsync(canal, messageId);
        morta.CorrelationId.ShouldBe(pedido.ToString());
        morta.Type.ShouldBe("OrderCreated");
        morta.Corpo.ShouldBe(System.Text.Encoding.UTF8.GetString(corpo));
        morta.Tentativas.ShouldBe(3);
        morta.Cabecalho(CabecalhosDaMensagem.Motivo).ShouldNotBeNullOrWhiteSpace();

        var destinos = worker.LogsDaMensagem(messageId).Where(linha => linha.Contains("falhou na tentativa")).ToList();
        destinos.Count.ShouldBe(4);
        destinos[0].ShouldContain("tentativa 0. Enviada para pedidos.processamento.retry.5s");
        destinos[1].ShouldContain("tentativa 1. Enviada para pedidos.processamento.retry.15s");
        destinos[2].ShouldContain("tentativa 2. Enviada para pedidos.processamento.retry.45s");
        destinos[3].ShouldContain("tentativa 3. Enviada para pedidos.processamento.dlq");

        (await canal.ContarAsync(Topologia.FilaDeProcessamento)).ShouldBe(0u);
        foreach (var fila in Topologia.FilasDeRetry)
        {
            (await canal.ContarAsync(fila)).ShouldBe(0u);
        }

        // A medida sai logo depois da confirmação do broker: pode chegar um instante depois da mensagem.
        await Esperar.AteAsync("a medida da DLQ", () => medicoes.De(MetricasDaMensageria.MensagensNaDlq).Count > 0);
        var motivo = morta.Cabecalho(CabecalhosDaMensagem.Motivo);
        var retry = medicoes.De(MetricasDaMensageria.TentativasDeRetry);
        retry.Count.ShouldBe(3);
        retry.ShouldAllBe(medicao => medicao.Valor == 1 && (string?)medicao.Atributos[MetricasDaMensageria.Motivo] == motivo);
        var naDlq = medicoes.De(MetricasDaMensageria.MensagensNaDlq).ShouldHaveSingleItem();
        naDlq.Valor.ShouldBe(1);
        naDlq.Atributos[MetricasDaMensageria.Motivo].ShouldBe(motivo);
    }

    [Fact]
    public async Task Pedido_que_nao_existe_na_conta_da_mensagem_vai_direto_para_a_DLQ_sem_retry()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.EsvaziarAsync(Topologia.FilaDeProcessamento);
        var venda = await banco.GravarVendaAsync(Dados.NovaConta());
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, new FakeTimeProvider(DateTimeOffset.UtcNow));
        using var medicoes = new MedicoesCapturadas(worker.Medidores);
        var messageId = Guid.CreateVersion7();

        // O pedido existe, mas em outra conta: o RLS e o filtro da conta o escondem, como se não existisse.
        var (propriedades, corpo) = MensageriaExtensions.OrderCreated(messageId, venda.Pedido.Id, Dados.NovaConta());
        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.PedidoCriado, propriedades, corpo);

        var morta = await EsperarNaDlqAsync(canal, messageId);
        morta.Tentativas.ShouldBe(0);
        morta.Cabecalho(CabecalhosDaMensagem.Motivo).ShouldBe("pedido.nao_encontrado");
        worker.LogsDaMensagem(messageId).ShouldNotContain(linha => linha.Contains("falhou na tentativa"));
        (await banco.StatusDoPedidoAsync(venda.Pedido.Id)).ShouldBe("Pendente");
        (await banco.VezesProcessadaAsync(messageId)).ShouldBe(0);

        await Esperar.AteAsync("a medida da DLQ", () => medicoes.De(MetricasDaMensageria.MensagensNaDlq).Count > 0);
        medicoes.De(MetricasDaMensageria.MensagensNaDlq).ShouldHaveSingleItem().Atributos[MetricasDaMensageria.Motivo].ShouldBe("pedido.nao_encontrado");
        medicoes.De(MetricasDaMensageria.TentativasDeRetry).ShouldBeEmpty();
    }

    [Fact]
    public async Task Mensagem_sem_a_conta_vai_direto_para_a_DLQ()
    {
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);
        await canal.EsvaziarAsync(Topologia.FilaDeProcessamento);
        await using var worker = await WorkerDeTeste.IniciarAsync(banco, new FakeTimeProvider(DateTimeOffset.UtcNow));
        var messageId = Guid.CreateVersion7();
        var (propriedades, corpo) = MensageriaExtensions.OrderCreated(messageId, new PedidoId(Guid.CreateVersion7()), Dados.NovaConta());
        propriedades.Headers.ShouldNotBeNull().Remove(CabecalhosDaMensagem.ContaId);

        await canal.PublicarAsync(Topologia.ExchangeDePedidos, Topologia.PedidoCriado, propriedades, corpo);

        var morta = await EsperarNaDlqAsync(canal, messageId);
        morta.Cabecalho(CabecalhosDaMensagem.Motivo).ShouldBe("mensagem.invalida");
    }

    private static async Task<MensagemOuvida> EsperarNaDlqAsync(CanalDeTeste canal, Guid messageId)
    {
        var naDlq = new List<MensagemOuvida>();
        await Esperar.AteAsync("a mensagem na DLQ", async () =>
        {
            naDlq.AddRange(await canal.RetirarTodasAsync(Topologia.FilaDeDeadLetter));
            return naDlq.Any(mensagem => mensagem.MessageId == messageId.ToString());
        });

        return naDlq.Single(mensagem => mensagem.MessageId == messageId.ToString());
    }
}
