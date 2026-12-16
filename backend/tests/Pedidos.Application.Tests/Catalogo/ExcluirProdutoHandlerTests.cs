using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo;

public sealed class ExcluirProdutoHandlerTests
{
    private readonly AmbienteDeProdutos _ambiente = new();

    [Fact]
    public async Task Produto_sem_pedido_e_excluido()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();
        var outro = await _ambiente.ComProdutoAsync("Teclado");

        var resultado = await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Sucesso.ShouldBeTrue();
        _ambiente.Produtos.Itens.ShouldHaveSingleItem().Id.ShouldBe(outro.Id);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Produto_com_pedido_nao_e_excluido()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();
        _ambiente.Produtos.ComPedidos.Add(cadastrado.Id);

        var resultado = await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.ComPedidos);
        _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Exclusao_trava_o_produto_antes_de_ler_e_de_conferir_os_pedidos()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();
        var inexistente = new ProdutoId(Guid.NewGuid());

        await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);
        await _ambiente.Excluir.ExecutarAsync(inexistente, CancellationToken.None);

        _ambiente.Produtos.Travados.ShouldBe([cadastrado.Id, inexistente]);
    }

    [Fact]
    public async Task Produto_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Excluir.ExecutarAsync(new ProdutoId(Guid.NewGuid()), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Produto_de_outra_conta_e_nao_encontrado_e_continua_la()
    {
        var deOutraConta = await _ambiente.ComProdutoAsync(conta: AmbienteDeProdutos.OutraConta);

        var resultado = await _ambiente.Excluir.ExecutarAsync(deOutraConta.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
        _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida_e_nada_e_travado()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Excluir.ExecutarAsync(cadastrado.Id, CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        _ambiente.Produtos.Travados.ShouldBeEmpty();
    }
}
