using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos;
using Pedidos.Application.Tests.Pedidos.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos;

public sealed class ResumirPedidosHandlerTests
{
    private readonly AmbienteDePedidos _ambiente = new();

    [Fact]
    public async Task Conta_sem_pedido_tem_zero_nos_tres_status()
    {
        await _ambiente.ComPedidoAsync(conta: AmbienteDePedidos.OutraConta);

        var resultado = await _ambiente.Resumir.ExecutarAsync(CancellationToken.None);

        resultado.Valor.ShouldBe(new ContagemPorStatus(Pendente: 0, Processando: 0, Finalizado: 0));
    }

    [Fact]
    public async Task Conta_os_pedidos_da_conta_em_cada_status()
    {
        var processando = await _ambiente.ComPedidoAsync();
        var finalizado = await _ambiente.ComPedidoAsync();
        await _ambiente.ComPedidoAsync();
        await _ambiente.ComPedidoAsync();
        await _ambiente.ComPedidoAsync(conta: AmbienteDePedidos.OutraConta);
        processando.IniciarProcessamento(AmbienteDePedidos.Agora);
        finalizado.IniciarProcessamento(AmbienteDePedidos.Agora);
        finalizado.Finalizar(AmbienteDePedidos.Agora);

        var resultado = await _ambiente.Resumir.ExecutarAsync(CancellationToken.None);

        resultado.Valor.ShouldBe(new ContagemPorStatus(Pendente: 2, Processando: 1, Finalizado: 1));
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Resumir.ExecutarAsync(CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
