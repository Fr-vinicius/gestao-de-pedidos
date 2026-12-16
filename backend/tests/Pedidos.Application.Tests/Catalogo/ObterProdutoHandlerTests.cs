using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo;

public sealed class ObterProdutoHandlerTests
{
    private readonly AmbienteDeProdutos _ambiente = new();

    [Fact]
    public async Task Devolve_o_produto_da_conta()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();

        var resultado = await _ambiente.Obter.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Valor.ShouldBe(cadastrado);
    }

    [Fact]
    public async Task Produto_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Obter.ExecutarAsync(new ProdutoId(Guid.NewGuid()), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
    }

    [Fact]
    public async Task Produto_de_outra_conta_e_nao_encontrado()
    {
        var deOutraConta = await _ambiente.ComProdutoAsync(conta: AmbienteDeProdutos.OutraConta);

        var resultado = await _ambiente.Obter.ExecutarAsync(deOutraConta.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Obter.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
