using Pedidos.Application.Catalogo.CadastrarProduto;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Pedidos.Domain.Comum;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo;

public sealed class CadastrarProdutoHandlerTests
{
    private readonly AmbienteDeProdutos _ambiente = new();

    [Fact]
    public async Task Cadastro_grava_o_produto_na_conta_da_sessao_e_devolve_o_cadastro()
    {
        var resultado = await _ambiente.Cadastrar.ExecutarAsync(
            new CadastrarProdutoComando("  Curso de Excel ", 249.90m),
            CancellationToken.None);

        var produto = _ambiente.Produtos.Itens.ShouldHaveSingleItem();
        produto.ContaId.ShouldBe(AmbienteDeProdutos.Conta);
        produto.Nome.Valor.ShouldBe("Curso de Excel");
        produto.Preco.Valor.ShouldBe(249.90m);
        produto.CriadoEm.ShouldBe(AmbienteDeProdutos.Agora);

        var cadastrado = resultado.Valor;
        cadastrado.Id.ShouldBe(produto.Id);
        cadastrado.Nome.ShouldBe(produto.Nome);
        cadastrado.Preco.ShouldBe(produto.Preco);
        cadastrado.CriadoEm.ShouldBe(AmbienteDeProdutos.Agora);

        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(1);
    }

    [Fact]
    public async Task Preco_do_cadastro_tem_sempre_duas_casas()
    {
        var resultado = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarProdutoComando("Curso de Excel", 10.5m), CancellationToken.None);

        resultado.Valor.Preco.Valor.Scale.ShouldBe((byte)2);
        resultado.Valor.Preco.Valor.ShouldBe(10.50m);
    }

    [Fact]
    public async Task Nome_repetido_e_aceito_e_cada_cadastro_tem_o_proprio_id()
    {
        var primeiro = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarProdutoComando("Curso de Excel", 100m), CancellationToken.None);
        var segundo = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarProdutoComando("Curso de Excel", 200m), CancellationToken.None);

        segundo.Valor.Id.ShouldNotBe(primeiro.Valor.Id);
        _ambiente.Produtos.Itens.Count.ShouldBe(2);
    }

    public static TheoryData<string?, string?, ErroDeDominio> CadastrosInvalidos => new()
    {
        { null, "10", ErrosDeNome.Obrigatorio },
        { "   ", "10", ErrosDeNome.Obrigatorio },
        { new string('a', 121), "10", ErrosDeNome.MuitoLongo },
        { "Curso de Excel", null, ErrosDeNome.Obrigatorio },
        { "Curso de Excel", "0", ErrosDeDinheiro.DeveSerPositivo },
        { "Curso de Excel", "-1", ErrosDeDinheiro.DeveSerPositivo },
        { "Curso de Excel", "10.555", ErrosDeDinheiro.CasasDecimais },
        { "Curso de Excel", "10000000000", ErrosDeDinheiro.AcimaDoLimite },
    };

    [Theory]
    [MemberData(nameof(CadastrosInvalidos))]
    public async Task Dado_invalido_e_recusado_e_nada_e_gravado(string? nome, string? preco, ErroDeDominio erroEsperado)
    {
        var resultado = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarProdutoComando(nome, Preco(preco)), CancellationToken.None);

        resultado.Erro.ShouldBe(erroEsperado);
        _ambiente.Produtos.Itens.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida_e_nada_e_gravado()
    {
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Cadastrar.ExecutarAsync(new CadastrarProdutoComando("Curso de Excel", 10m), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
        _ambiente.Produtos.Itens.ShouldBeEmpty();
        _ambiente.UnidadeDeTrabalho.Gravacoes.ShouldBe(0);
    }

    // Decimal não é aceito como dado de teoria: o preço vem em texto.
    internal static decimal? Preco(string? texto) =>
        texto is null ? null : decimal.Parse(texto, System.Globalization.CultureInfo.InvariantCulture);
}
