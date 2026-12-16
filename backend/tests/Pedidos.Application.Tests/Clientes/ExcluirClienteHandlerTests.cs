using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Clientes.Suporte;
using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes;

public sealed class ExcluirClienteHandlerTests
{
    private readonly AmbienteDeClientes _ambiente = new();

    [Fact]
    public async Task Cliente_sem_pedido_e_excluido()
    {
        var cadastrado = await _ambiente.ComClienteAsync();
        var outro = await _ambiente.ComClienteAsync("João Lima");

        var resultado = await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue();
        _ambiente.Clientes.Itens.ShouldHaveSingleItem().Id.ShouldBe(outro.Id);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Cliente_com_pedido_nao_e_excluido()
    {
        var cadastrado = await _ambiente.ComClienteAsync();
        _ambiente.Clientes.ComPedidos.Add(cadastrado.Id);

        var resultado = await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.ComPedidos);
        _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Exclusao_trava_o_cliente_antes_de_ler_e_de_conferir_os_pedidos()
    {
        var cadastrado = await _ambiente.ComClienteAsync();
        var inexistente = new ClienteId(Guid.NewGuid());

        await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);
        await _ambiente.Excluir.ExecutarAsync(inexistente, CancellationToken.None);

        _ambiente.Clientes.Travados.ShouldBe([cadastrado.Id, inexistente]);
    }

    [Fact]
    public async Task Cliente_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Excluir.ExecutarAsync(new ClienteId(Guid.NewGuid()), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Cliente_de_outra_conta_e_nao_encontrado_e_continua_la()
    {
        var deOutraConta = await _ambiente.ComClienteAsync(conta: AmbienteDeClientes.OutraConta);

        var resultado = await _ambiente.Excluir.ExecutarAsync(deOutraConta.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeCliente.NaoEncontrado);
        _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida_e_nada_e_travado()
    {
        var cadastrado = await _ambiente.ComClienteAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Clientes.Itens.ShouldHaveSingleItem();
        _ambiente.Clientes.Travados.ShouldBeEmpty();
    }
}
