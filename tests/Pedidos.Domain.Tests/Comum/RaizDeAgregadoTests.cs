using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Pedidos.Domain.Pedidos;
using Pedidos.Domain.Tests.Suporte;
using Shouldly;

namespace Pedidos.Domain.Tests.Comum;

public sealed class RaizDeAgregadoTests
{
    [Fact]
    public void Agregado_entrega_os_eventos_pela_interface_comum()
    {
        IAgregadoComEventos agregado = Dados.PedidoPendente();

        agregado.Eventos.ShouldHaveSingleItem().ShouldBeOfType<PedidoCriado>();
    }

    [Fact]
    public void Limpar_pela_interface_comum_esvazia_os_eventos_do_agregado()
    {
        var pedido = Dados.PedidoPendente();
        IAgregadoComEventos agregado = pedido;

        agregado.LimparEventos();

        pedido.Eventos.ShouldBeEmpty();
    }

    [Fact]
    public void Agregado_que_nao_registra_evento_tambem_atende_a_interface_comum()
    {
        var cliente = Cliente.Cadastrar(
            new ClienteId(Guid.Parse("0193f6a3-0000-7000-8000-000000000001")),
            Dados.Conta,
            Dados.Cliente(),
            null,
            Dados.Agora);

        cliente.ShouldBeAssignableTo<IAgregadoComEventos>().ShouldNotBeNull().Eventos.ShouldBeEmpty();
    }
}
