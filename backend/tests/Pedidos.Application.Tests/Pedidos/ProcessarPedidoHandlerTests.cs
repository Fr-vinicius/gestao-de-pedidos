using System.Diagnostics;
using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Pedidos.ProcessarPedido;
using Pedidos.Application.Tests.Pedidos.Suporte;
using Pedidos.Application.Tests.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos;

public sealed class ProcessarPedidoHandlerTests
{
    private static readonly Guid Mensagem = Guid.Parse("0193f6a2-0000-7000-8000-0000000000f1");
    private static readonly TimeSpan Espera = EsperaDoProcessamento.Padrao.Duracao;

    private readonly AmbienteDePedidos _ambiente = new();

    private Task<Resultado<DesfechoDoProcessamento>> ProcessarAsync(PedidoId pedido, CancellationToken cancellationToken = default) =>
        _ambiente.Processar.ExecutarAsync(new ProcessarPedidoComando(Mensagem, pedido), cancellationToken);

    [Fact]
    public async Task Pedido_pendente_passa_por_processando_e_termina_finalizado_depois_da_espera()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        var criadoEm = AmbienteDePedidos.Agora;

        var processamento = ProcessarAsync(pedido.Id);
        _ambiente.Relogio.Advance(Espera);
        var resultado = await processamento;

        resultado.Valor.ShouldBe(DesfechoDoProcessamento.Concluido);
        pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
        pedido.Historico.ShouldBe(
        [
            new AlteracaoDeStatus(null, StatusDoPedido.Pendente, criadoEm),
            new AlteracaoDeStatus(StatusDoPedido.Pendente, StatusDoPedido.Processando, criadoEm),
            new AlteracaoDeStatus(StatusDoPedido.Processando, StatusDoPedido.Finalizado, criadoEm + Espera),
        ]);
        pedido.Eventos.OfType<StatusDoPedidoAlterado>().Select(evento => evento.StatusNovo)
            .ShouldBe([StatusDoPedido.Processando, StatusDoPedido.Finalizado]);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(2);
        _ambiente.MensagensProcessadas.Registradas.ShouldBe(
            [(ProcessarPedidoHandler.Consumidor, Mensagem, criadoEm + Espera)]);
    }

    [Fact]
    public async Task Durante_a_espera_o_processando_ja_foi_gravado_e_a_mensagem_ainda_nao_foi_registrada()
    {
        var pedido = await _ambiente.ComPedidoAsync();

        var processamento = ProcessarAsync(pedido.Id);

        processamento.IsCompleted.ShouldBeFalse();
        pedido.Status.ShouldBe(StatusDoPedido.Processando);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
        _ambiente.MensagensProcessadas.Registradas.ShouldBeEmpty();

        _ambiente.Relogio.Advance(Espera);
        await processamento;

        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(2);
        _ambiente.MensagensProcessadas.Registradas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task A_espera_e_de_5_segundos_no_relogio_injetado()
    {
        var pedido = await _ambiente.ComPedidoAsync();

        var processamento = ProcessarAsync(pedido.Id);
        _ambiente.Relogio.Advance(Espera - TimeSpan.FromTicks(1));

        processamento.IsCompleted.ShouldBeFalse();
        pedido.Status.ShouldBe(StatusDoPedido.Processando);

        _ambiente.Relogio.Advance(TimeSpan.FromTicks(1));
        (await processamento).Valor.ShouldBe(DesfechoDoProcessamento.Concluido);
        pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
    }

    [Fact]
    public async Task Mensagem_ja_processada_so_e_reconhecida_sem_tocar_no_pedido()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        _ambiente.MensagensProcessadas.Registrar(ProcessarPedidoHandler.Consumidor, Mensagem, AmbienteDePedidos.Agora);

        var resultado = await ProcessarAsync(pedido.Id);

        resultado.Valor.ShouldBe(DesfechoDoProcessamento.JaProcessada);
        pedido.Status.ShouldBe(StatusDoPedido.Pendente);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
        _ambiente.MensagensProcessadas.Registradas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Mensagem_processada_por_outro_consumidor_nao_conta_como_processada_por_este()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        _ambiente.MensagensProcessadas.Registrar("outro-consumidor", Mensagem, AmbienteDePedidos.Agora);

        var processamento = ProcessarAsync(pedido.Id);
        _ambiente.Relogio.Advance(Espera);

        (await processamento).Valor.ShouldBe(DesfechoDoProcessamento.Concluido);
        pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
    }

    [Fact]
    public async Task Pedido_ja_em_processando_e_retomado_sem_repetir_a_transicao_e_termina_finalizado()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        pedido.IniciarProcessamento(AmbienteDePedidos.Agora).Sucesso.ShouldBeTrue();
        pedido.LimparEventos();

        var processamento = ProcessarAsync(pedido.Id);
        _ambiente.Relogio.Advance(Espera);
        var resultado = await processamento;

        resultado.Valor.ShouldBe(DesfechoDoProcessamento.Concluido);
        pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
        pedido.Historico.Select(linha => linha.StatusNovo)
            .ShouldBe([StatusDoPedido.Pendente, StatusDoPedido.Processando, StatusDoPedido.Finalizado]);
        pedido.Eventos.ShouldHaveSingleItem().ShouldBeOfType<StatusDoPedidoAlterado>()
            .StatusNovo.ShouldBe(StatusDoPedido.Finalizado);
        _ambiente.MensagensProcessadas.Registradas.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Pedido_que_nao_existe_e_nao_encontrado_e_nada_e_gravado()
    {
        var resultado = await ProcessarAsync(new PedidoId(Guid.CreateVersion7()));

        resultado.Erro.ShouldBe(ErrosDePedido.NaoEncontrado);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
        _ambiente.MensagensProcessadas.Registradas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pedido_de_outra_conta_e_nao_encontrado()
    {
        var pedido = await _ambiente.ComPedidoAsync(conta: AmbienteDePedidos.OutraConta);

        var resultado = await ProcessarAsync(pedido.Id);

        resultado.Erro.ShouldBe(ErrosDePedido.NaoEncontrado);
        pedido.Status.ShouldBe(StatusDoPedido.Pendente);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Pedido_ja_finalizado_sem_a_mensagem_registrada_e_transicao_invalida_e_nada_e_gravado()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        pedido.IniciarProcessamento(AmbienteDePedidos.Agora).Sucesso.ShouldBeTrue();
        pedido.Finalizar(AmbienteDePedidos.Agora).Sucesso.ShouldBeTrue();

        var resultado = await ProcessarAsync(pedido.Id);

        resultado.Erro.ShouldBe(ErrosDePedido.TransicaoInvalida(StatusDoPedido.Finalizado, StatusDoPedido.Processando));
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
        _ambiente.MensagensProcessadas.Registradas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Sem_conta_na_sessao_a_sessao_e_invalida()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await ProcessarAsync(pedido.Id);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Parada_durante_a_espera_deixa_o_pedido_em_processando_e_a_mensagem_sem_registro()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        using var parada = new CancellationTokenSource();

        var processamento = ProcessarAsync(pedido.Id, parada.Token);
        await parada.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => processamento);
        pedido.Status.ShouldBe(StatusDoPedido.Processando);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
        _ambiente.MensagensProcessadas.Registradas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Pedido_finalizado_soma_um_em_finalizados_e_mede_o_tempo_desde_a_criacao()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        var naFila = TimeSpan.FromSeconds(2);
        _ambiente.Relogio.Advance(naFila);
        using var medicoes = new MedicoesCapturadas(_ambiente.Medidores);

        var processamento = ProcessarAsync(pedido.Id);
        _ambiente.Relogio.Advance(Espera);
        await processamento;

        medicoes.De(MetricasDePedidos.Finalizados).ShouldHaveSingleItem().Valor.ShouldBe(1);
        medicoes.De(MetricasDePedidos.TempoDeProcessamento).ShouldHaveSingleItem().Valor.ShouldBe((naFila + Espera).TotalSeconds);
    }

    [Fact]
    public async Task Mensagem_ja_processada_nao_mede_outro_finalizado()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        _ambiente.MensagensProcessadas.Registrar(ProcessarPedidoHandler.Consumidor, Mensagem, AmbienteDePedidos.Agora);
        using var medicoes = new MedicoesCapturadas(_ambiente.Medidores);

        (await ProcessarAsync(pedido.Id)).Valor.ShouldBe(DesfechoDoProcessamento.JaProcessada);

        medicoes.De(MetricasDePedidos.Finalizados).ShouldBeEmpty();
        medicoes.De(MetricasDePedidos.TempoDeProcessamento).ShouldBeEmpty();
    }

    [Fact]
    public async Task Cada_etapa_e_um_span_filho_do_span_em_andamento_com_a_conta_e_o_pedido()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        using var spans = new SpansCapturados(Rastreamento.Fonte);
        using var consumo = new Activity("consumir OrderCreated").Start();

        var processamento = ProcessarAsync(pedido.Id);
        _ambiente.Relogio.Advance(Espera);
        await processamento;

        var etapas = spans.DoTrace(consumo.TraceId);
        etapas.Select(span => span.DisplayName).ShouldBe(["iniciar processamento", "esperar processamento", "finalizar pedido"]);
        etapas.ShouldAllBe(span => span.ParentSpanId == consumo.SpanId);
        etapas.ShouldAllBe(span => (string?)span.GetTagItem(Rastreamento.PedidoId) == pedido.Id.ToString());
        etapas.ShouldAllBe(span => (string?)span.GetTagItem(Rastreamento.ContaId) == AmbienteDePedidos.Conta.ToString());
    }
}
