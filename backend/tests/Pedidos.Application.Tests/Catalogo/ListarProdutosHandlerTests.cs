using Pedidos.Application.Catalogo.ListarProdutos;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Catalogo.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Catalogo;

public sealed class ListarProdutosHandlerTests
{
    private readonly AmbienteDeProdutos _ambiente = new();

    private static ListarProdutosFiltro Filtro(
        string? busca = null,
        string? nome = null,
        string? ordem = null,
        int? pagina = null,
        int? tamanho = null) =>
        new(busca, nome, ordem, pagina, tamanho);

    private async Task ProdutoAsync(string nome, decimal preco)
    {
        _ambiente.Relogio.Advance(TimeSpan.FromMinutes(1));
        await _ambiente.ComProdutoAsync(nome, preco);
    }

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

    public static TheoryData<string, string[]> Ordens => new()
    {
        { "nome:asc", ["ana", "Bia", "Caio"] },
        { "nome:desc", ["Caio", "Bia", "ana"] },
        { "preco:asc", ["ana", "Caio", "Bia"] },
        { "preco:desc", ["Bia", "Caio", "ana"] },
        { "criado_em:asc", ["Bia", "ana", "Caio"] },
        { "criado_em:desc", ["Caio", "ana", "Bia"] },
    };

    [Theory]
    [MemberData(nameof(Ordens))]
    public async Task Cada_campo_da_lista_fechada_ordena_nas_duas_direcoes(string ordem, string[] nomes)
    {
        await ProdutoAsync("Bia", 30m);
        await ProdutoAsync("ana", 10m);
        await ProdutoAsync("Caio", 20m);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Valor.Itens.Select(produto => produto.Nome.Valor).ShouldBe(nomes);
    }

    [Fact]
    public async Task Em_empate_o_id_desempata_na_mesma_direcao()
    {
        var primeiro = await _ambiente.ComProdutoAsync("Teclado", 10m);
        var segundo = await _ambiente.ComProdutoAsync("Mouse", 10m);

        var crescente = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: "preco:asc"), CancellationToken.None);
        var decrescente = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: "preco:desc"), CancellationToken.None);

        crescente.Valor.Itens.Select(produto => produto.Id).ShouldBe([primeiro.Id, segundo.Id]);
        decrescente.Valor.Itens.Select(produto => produto.Id).ShouldBe([segundo.Id, primeiro.Id]);
    }

    [Theory]
    [InlineData("preco")]
    [InlineData("preco:")]
    [InlineData("preco:DESC")]
    [InlineData("id:asc")]
    [InlineData("valor:asc")]
    [InlineData("email:asc")]
    [InlineData("nome:asc:desc")]
    [InlineData(":asc")]
    public async Task Ordem_fora_do_formato_ou_da_lista_de_campos_e_recusada(string ordem)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeFiltroDeProdutos.OrdemInvalida);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Sem_ordem_a_lista_sai_por_nome_de_a_a_z(string? ordem)
    {
        await ProdutoAsync("Caio", 10m);
        await ProdutoAsync("ana", 30m);
        await ProdutoAsync("Bia", 20m);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Valor.Itens.Select(produto => produto.Nome.Valor).ShouldBe(["ana", "Bia", "Caio"]);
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
