using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo;

public sealed class ListarProdutosHandlerTests
{
    private readonly AmbienteDeProdutos _ambiente = new();

    private static ListarProdutosFiltro Filtro(string? busca = null, string? nome = null, int? pagina = null, int? tamanho = null) =>
        new(busca, nome, pagina, tamanho);

    [Fact]
    public async Task Sem_filtro_devolve_a_primeira_pagina_de_100_com_os_produtos_da_conta()
    {
        await _ambiente.ComProdutoAsync("Teclado");
        await _ambiente.ComProdutoAsync("Curso de Excel");
        await _ambiente.ComProdutoAsync("Produto da outra conta", conta: AmbienteDeProdutos.OutraConta);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(), CancellationToken.None);

        var pagina = resultado.Valor;
        pagina.Itens.Select(produto => produto.Nome.Valor).ShouldBe(["Curso de Excel", "Teclado"]);
        pagina.Total.ShouldBe(2);
        pagina.Paginacao.Pagina.ShouldBe(1);
        pagina.Paginacao.Tamanho.ShouldBe(100);
    }

    [Fact]
    public async Task Paginacao_e_filtros_chegam_a_consulta()
    {
        foreach (var nome in new[] { "Curso A", "Curso B", "Curso C", "Teclado" })
        {
            await _ambiente.ComProdutoAsync(nome);
        }

        var porTrecho = await _ambiente.Listar.ExecutarAsync(Filtro(busca: " CURSO ", pagina: 2, tamanho: 2), CancellationToken.None);
        var porNome = await _ambiente.Listar.ExecutarAsync(Filtro(nome: "TECLADO"), CancellationToken.None);

        porTrecho.Valor.Itens.Select(produto => produto.Nome.Valor).ShouldBe(["Curso C"]);
        porTrecho.Valor.Total.ShouldBe(3);
        porTrecho.Valor.Paginacao.Pagina.ShouldBe(2);
        porTrecho.Valor.Paginacao.Tamanho.ShouldBe(2);
        porNome.Valor.Itens.Select(produto => produto.Nome.Valor).ShouldBe(["Teclado"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100_001)]
    public async Task Pagina_fora_da_faixa_e_recusada(int pagina)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(pagina: pagina), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDePaginacao.PaginaInvalida);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Tamanho_fora_da_faixa_e_recusado(int tamanho)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(tamanho: tamanho), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDePaginacao.TamanhoInvalido);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        await _ambiente.ComProdutoAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
