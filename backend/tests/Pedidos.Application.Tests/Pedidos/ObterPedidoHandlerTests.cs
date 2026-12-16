using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Pedidos.Suporte;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos;

public sealed class ObterPedidoHandlerTests
{
    private readonly AmbienteDePedidos _ambiente = new();

    [Fact]
    public async Task Detalhe_devolve_o_pedido_e_o_historico_na_ordem_dos_status()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        pedido.IniciarProcessamento(AmbienteDePedidos.Agora.AddSeconds(1));
        pedido.Finalizar(AmbienteDePedidos.Agora.AddSeconds(6));

        var resultado = await _ambiente.Obter.ExecutarAsync(pedido.Id, CancellationToken.None);

        var detalhe = resultado.Valor;
        detalhe.Pedido.Id.ShouldBe(pedido.Id);
        detalhe.Pedido.Status.ShouldBe(StatusDoPedido.Finalizado);
        detalhe.Pedido.Cliente.Valor.ShouldBe("Maria Souza");
        detalhe.Pedido.Produto.Valor.ShouldBe("Curso de Excel");
        detalhe.Historico.ShouldBe(
        [
            new AlteracaoDeStatus(null, StatusDoPedido.Pendente, AmbienteDePedidos.Agora),
            new AlteracaoDeStatus(StatusDoPedido.Pendente, StatusDoPedido.Processando, AmbienteDePedidos.Agora.AddSeconds(1)),
            new AlteracaoDeStatus(StatusDoPedido.Processando, StatusDoPedido.Finalizado, AmbienteDePedidos.Agora.AddSeconds(6)),
        ]);
    }

    [Fact]
    public async Task Pedido_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Obter.ExecutarAsync(new PedidoId(Guid.NewGuid()), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDePedido.NaoEncontrado);
    }

    [Fact]
    public async Task Pedido_de_outra_conta_e_nao_encontrado()
    {
        var deOutraConta = await _ambiente.ComPedidoAsync(conta: AmbienteDePedidos.OutraConta);

        var resultado = await _ambiente.Obter.ExecutarAsync(deOutraConta.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDePedido.NaoEncontrado);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        var pedido = await _ambiente.ComPedidoAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Obter.ExecutarAsync(pedido.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
