using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos.Integracao;

public sealed class ConversorDeEventosDePedidoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 17, 14, 32, 5, TimeSpan.Zero);
    private static readonly PedidoId Pedido = new(Guid.Parse("0193f6a2-7c1e-7b3a-9c51-2f4e8d1a6b90"));
    private static readonly ContaId Conta = new(Guid.Parse("0193f6a0-1d2e-7f40-8a11-5b6c7d8e9f01"));

    [Fact]
    public void Pedido_criado_vira_OrderCreated_com_o_id_do_pedido_como_correlation_id()
    {
        var evento = new PedidoCriado(Pedido, Conta, Dinheiro.Criar(249.90m).Valor, Agora);

        var mensagem = ConversorDeEventosDePedido.Converter(evento).ShouldBeOfType<OrderCreated>();

        mensagem.EventType.ShouldBe("OrderCreated");
        mensagem.Versao.ShouldBe(1);
        mensagem.CorrelationId.ShouldBe(Pedido.Valor);
        mensagem.PedidoId.ShouldBe(Pedido.Valor);
        mensagem.ContaId.ShouldBe(Conta.Valor);
        mensagem.Valor.ShouldBe(249.90m);
        mensagem.DataCriacao.ShouldBe(Agora.UtcDateTime);
        mensagem.DataCriacao.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public void Status_alterado_vira_OrderStatusChanged_com_os_status_na_grafia_do_enunciado()
    {
        var evento = new StatusDoPedidoAlterado(
            Pedido,
            Conta,
            StatusDoPedido.Processando,
            StatusDoPedido.Finalizado,
            NomeDoCliente.Criar("Maria Souza").Valor,
            NomeDoProduto.Criar("Curso de Excel").Valor,
            Agora);

        var mensagem = ConversorDeEventosDePedido.Converter(evento).ShouldBeOfType<OrderStatusChanged>();

        mensagem.EventType.ShouldBe("OrderStatusChanged");
        mensagem.Versao.ShouldBe(1);
        mensagem.CorrelationId.ShouldBe(Pedido.Valor);
        mensagem.PedidoId.ShouldBe(Pedido.Valor);
        mensagem.ContaId.ShouldBe(Conta.Valor);
        mensagem.StatusAnterior.ShouldBe("Processando");
        mensagem.StatusNovo.ShouldBe("Finalizado");
        mensagem.OcorridoEm.ShouldBe(Agora.UtcDateTime);
        mensagem.OcorridoEm.Kind.ShouldBe(DateTimeKind.Utc);
        mensagem.ClienteNome.ShouldBe("Maria Souza");
        mensagem.ProdutoNome.ShouldBe("Curso de Excel");
    }

    [Fact]
    public void Evento_de_dominio_sem_mensagem_definida_e_recusado()
    {
        var evento = new EventoSemMensagem(Agora);

        Should.Throw<InvalidOperationException>(() => ConversorDeEventosDePedido.Converter(evento))
            .Message.ShouldContain(nameof(EventoSemMensagem));
    }

    private sealed record EventoSemMensagem(DateTimeOffset OcorridoEm) : EventoDeDominio(OcorridoEm);
}
