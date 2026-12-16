using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Clientes.Suporte;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes;

public sealed class ObterClienteHandlerTests
{
    private readonly AmbienteDeClientes _ambiente = new();

    [Fact]
    public async Task Devolve_o_cliente_da_conta()
    {
        var cadastrado = await _ambiente.ComClienteAsync(email: "maria@exemplo.com");

        var resultado = await _ambiente.Obter.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Valor.ShouldBe(cadastrado);
    }

    [Fact]
    public async Task Cliente_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Obter.ExecutarAsync(new ClienteId(Guid.NewGuid()), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
    }

    [Fact]
    public async Task Cliente_de_outra_conta_e_nao_encontrado()
    {
        var deOutraConta = await _ambiente.ComClienteAsync(conta: AmbienteDeClientes.OutraConta);

        var resultado = await _ambiente.Obter.ExecutarAsync(deOutraConta.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        var cadastrado = await _ambiente.ComClienteAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Obter.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
