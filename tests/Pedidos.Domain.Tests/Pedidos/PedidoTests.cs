using System.Reflection;
using Pedidos.Domain.Pedidos;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Pedidos;

public sealed class PedidoTests
{
    private static readonly DateTimeOffset UmSegundoDepois = Dados.Agora.AddSeconds(1);
    private static readonly DateTimeOffset SeisSegundosDepois = Dados.Agora.AddSeconds(6);

    [Fact]
    public void Pedido_novo_nasce_pendente_com_a_primeira_linha_do_historico()
    {
        var pedido = Dados.PedidoPendente();

        pedido.Status.ShouldBe(StatusDoPedido.Pendente);
        pedido.DataCriacao.ShouldBe(Dados.Agora);
        pedido.AtualizadoEm.ShouldBe(Dados.Agora);
        pedido.Historico.ShouldBe([new AlteracaoDeStatus(null, StatusDoPedido.Pendente, Dados.Agora)]);
    }

    [Fact]
    public void Pedido_novo_guarda_o_cliente_o_produto_e_o_valor_da_venda()
    {
        var pedido = Dados.PedidoPendente();

        pedido.ContaId.ShouldBe(Dados.Conta);
        pedido.Cliente.Nome.Valor.ShouldBe("Maria Souza");
        pedido.Produto.Nome.Valor.ShouldBe("Curso de Excel");
        pedido.Produto.PrecoDeCadastro.Valor.ShouldBe(249.90m);
        pedido.Valor.Valor.ShouldBe(199.90m);
    }

    [Fact]
    public void Pedido_novo_registra_o_evento_de_criacao()
    {
        var pedido = Dados.PedidoPendente();

        var evento = pedido.Eventos.ShouldHaveSingleItem().ShouldBeOfType<PedidoCriado>();
        evento.PedidoId.ShouldBe(pedido.Id);
        evento.ContaId.ShouldBe(Dados.Conta);
        evento.Valor.ShouldBe(pedido.Valor);
        evento.OcorridoEm.ShouldBe(Dados.Agora);
    }

    [Fact]
    public void Pedido_pendente_vai_para_processando()
    {
        var pedido = Dados.PedidoPendente();

        var resultado = pedido.IniciarProcessamento(UmSegundoDepois);

        resultado.Valor.ShouldBe(Transicao.Aplicada);
        pedido.Status.ShouldBe(StatusDoPedido.Processando);
        pedido.AtualizadoEm.ShouldBe(UmSegundoDepois);
        pedido.Historico[^1].ShouldBe(
            new AlteracaoDeStatus(StatusDoPedido.Pendente, StatusDoPedido.Processando, UmSegundoDepois));
    }

    [Fact]
    public void Pedido_processando_vai_para_finalizado()
    {
        var pedido = Dados.PedidoPendente();
        pedido.IniciarProcessamento(UmSegundoDepois);

        var resultado = pedido.Finalizar(SeisSegundosDepois);

        resultado.Valor.ShouldBe(Transicao.Aplicada);
        pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
        pedido.AtualizadoEm.ShouldBe(SeisSegundosDepois);
    }

    [Fact]
    public void Historico_completo_segue_a_ordem_pendente_processando_finalizado()
    {
        var pedido = Dados.PedidoPendente();
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.Finalizar(SeisSegundosDepois);

        pedido.Historico.ShouldBe(
        [
            new AlteracaoDeStatus(null, StatusDoPedido.Pendente, Dados.Agora),
            new AlteracaoDeStatus(StatusDoPedido.Pendente, StatusDoPedido.Processando, UmSegundoDepois),
            new AlteracaoDeStatus(StatusDoPedido.Processando, StatusDoPedido.Finalizado, SeisSegundosDepois),
        ]);
    }

    [Fact]
    public void Cada_mudanca_de_status_registra_um_evento_com_cliente_e_produto()
    {
        var pedido = Dados.PedidoPendente();
        pedido.LimparEventos();

        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.Finalizar(SeisSegundosDepois);

        pedido.Eventos.ShouldBe(
        [
            new StatusDoPedidoAlterado(
                pedido.Id, Dados.Conta, StatusDoPedido.Pendente, StatusDoPedido.Processando,
                pedido.Cliente.Nome, pedido.Produto.Nome, UmSegundoDepois),
            new StatusDoPedidoAlterado(
                pedido.Id, Dados.Conta, StatusDoPedido.Processando, StatusDoPedido.Finalizado,
                pedido.Cliente.Nome, pedido.Produto.Nome, SeisSegundosDepois),
        ]);
    }

    [Fact]
    public void Pedido_pendente_nao_vai_direto_para_finalizado()
    {
        var pedido = Dados.PedidoPendente();
        pedido.LimparEventos();

        var resultado = pedido.Finalizar(UmSegundoDepois);

        resultado.Falhou.ShouldBeTrue();
        resultado.Erro?.Codigo.ShouldBe(ErrosDePedido.CodigoDeTransicaoInvalida);
        pedido.Status.ShouldBe(StatusDoPedido.Pendente);
        pedido.Historico.Count.ShouldBe(1);
        pedido.Eventos.ShouldBeEmpty();
    }

    [Fact]
    public void Pedido_finalizado_nao_volta_para_processando()
    {
        var pedido = Dados.PedidoPendente();
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.Finalizar(SeisSegundosDepois);
        pedido.LimparEventos();

        var resultado = pedido.IniciarProcessamento(SeisSegundosDepois.AddSeconds(1));

        resultado.Falhou.ShouldBeTrue();
        resultado.Erro?.Codigo.ShouldBe(ErrosDePedido.CodigoDeTransicaoInvalida);
        pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
        pedido.Historico.Count.ShouldBe(3);
        pedido.Eventos.ShouldBeEmpty();
    }

    [Fact]
    public void Iniciar_processamento_repetido_nao_gera_evento_nem_historico()
    {
        var pedido = Dados.PedidoPendente();
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.LimparEventos();

        var resultado = pedido.IniciarProcessamento(SeisSegundosDepois);

        resultado.Valor.ShouldBe(Transicao.JaEstavaNesteStatus);
        pedido.Status.ShouldBe(StatusDoPedido.Processando);
        pedido.AtualizadoEm.ShouldBe(UmSegundoDepois);
        pedido.Historico.Count.ShouldBe(2);
        pedido.Eventos.ShouldBeEmpty();
    }

    [Fact]
    public void Finalizar_repetido_nao_gera_evento_nem_historico()
    {
        var pedido = Dados.PedidoPendente();
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.Finalizar(SeisSegundosDepois);
        pedido.LimparEventos();

        var resultado = pedido.Finalizar(SeisSegundosDepois.AddSeconds(30));

        resultado.Valor.ShouldBe(Transicao.JaEstavaNesteStatus);
        pedido.AtualizadoEm.ShouldBe(SeisSegundosDepois);
        pedido.Historico.Count.ShouldBe(3);
        pedido.Eventos.ShouldBeEmpty();
    }

    [Fact]
    public void O_historico_nunca_repete_um_status()
    {
        var pedido = Dados.PedidoPendente();
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.IniciarProcessamento(UmSegundoDepois);
        pedido.Finalizar(SeisSegundosDepois);
        pedido.Finalizar(SeisSegundosDepois);

        pedido.Historico.Select(linha => linha.StatusNovo).ShouldBeUnique();
    }

    [Fact]
    public void Nada_fora_do_agregado_altera_o_status_nem_os_dados_da_venda()
    {
        var propriedadesComSetPublico = typeof(Pedido)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(propriedade => propriedade.SetMethod is { IsPublic: true })
            .Select(propriedade => propriedade.Name);

        propriedadesComSetPublico.ShouldBeEmpty();
    }

    [Fact]
    public void Os_status_sao_exatamente_os_tres_do_enunciado()
    {
        Enum.GetNames<StatusDoPedido>().ShouldBe(["Pendente", "Processando", "Finalizado"]);
    }
}
