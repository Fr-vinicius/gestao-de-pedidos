using Pedidos.Application.Catalogo.AlterarProduto;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Pedidos.Domain.Catalogo;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo;

public sealed class AlterarProdutoHandlerTests
{
    private readonly AmbienteDeProdutos _ambiente = new();

    [Fact]
    public async Task Alteracao_troca_o_nome_e_o_preco_e_devolve_o_cadastro()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();

        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarProdutoComando(cadastrado.Id, " Curso de Excel Avançado ", 399.5m),
            CancellationToken.None);

        var produto = _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        produto.Nome.Valor.ShouldBe("Curso de Excel Avançado");
        produto.Preco.Valor.ShouldBe(399.50m);
        produto.CriadoEm.ShouldBe(cadastrado.CriadoEm);

        resultado.Valor.Id.ShouldBe(cadastrado.Id);
        resultado.Valor.Nome.Valor.ShouldBe("Curso de Excel Avançado");
        resultado.Valor.Preco.Valor.Scale.ShouldBe((byte)2);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Alteracao_trava_o_produto_antes_de_ler()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();

        await _ambiente.Alterar.ExecutarAsync(new AlterarProdutoComando(cadastrado.Id, "Outro nome", 10m), CancellationToken.None);

        _ambiente.Produtos.Travados.ShouldBe([cadastrado.Id]);
    }

    [Fact]
    public async Task Produto_que_nao_existe_e_nao_encontrado()
    {
        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarProdutoComando(new ProdutoId(Guid.NewGuid()), "Curso de Excel", 10m),
            CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Produto_de_outra_conta_e_nao_encontrado_e_continua_como_estava()
    {
        var deOutraConta = await _ambiente.ComProdutoAsync("Produto da outra conta", conta: AmbienteDeProdutos.OutraConta);

        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarProdutoComando(deOutraConta.Id, "Tomado", 1m),
            CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeProduto.NaoEncontrado);
        var produto = _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        produto.Nome.Valor.ShouldBe("Produto da outra conta");
        produto.Preco.Valor.ShouldBe(249.90m);
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    public static TheoryData<string?, string?, ErroDeDominio> AlteracoesInvalidas => new()
    {
        { " ", "10", ErrosDeNome.Obrigatorio },
        { new string('a', 121), "10", ErrosDeNome.MuitoLongo },
        { "Curso de Excel", null, ErrosDeNome.Obrigatorio },
        { "Curso de Excel", "0", ErrosDeDinheiro.DeveSerPositivo },
        { "Curso de Excel", "10.555", ErrosDeDinheiro.CasasDecimais },
    };

    [Theory]
    [MemberData(nameof(AlteracoesInvalidas))]
    public async Task Dado_invalido_e_recusado_antes_de_travar_e_o_produto_continua_como_estava(
        string? nome,
        string? preco,
        ErroDeDominio erroEsperado)
    {
        var cadastrado = await _ambiente.ComProdutoAsync();

        var resultado = await _ambiente.Alterar.ExecutarAsync(
            new AlterarProdutoComando(cadastrado.Id, nome, CadastrarProdutoHandlerTests.Preco(preco)),
            CancellationToken.None);

        resultado.Erro.ShouldBe(erroEsperado);
        var produto = _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        produto.Nome.Valor.ShouldBe("Curso de Excel");
        produto.Preco.Valor.ShouldBe(249.90m);
        _ambiente.Produtos.Travados.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        var cadastrado = await _ambiente.ComProdutoAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Alterar.ExecutarAsync(new AlterarProdutoComando(cadastrado.Id, "Outro nome", 10m), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Produtos.Itens.ShouldHaveSingleItem().Nome.Valor.ShouldBe("Curso de Excel");
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }
}
