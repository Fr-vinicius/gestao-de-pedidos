using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Clientes.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes;

public sealed class ListarClientesHandlerTests
{
    private readonly AmbienteDeClientes _ambiente = new();

    private static ListarClientesFiltro Filtro(string? busca = null, string? nome = null, int? pagina = null, int? tamanho = null) =>
        new(busca, nome, pagina, tamanho);

    [Fact]
    public async Task Sem_filtro_devolve_a_primeira_pagina_de_100_com_os_clientes_da_conta()
    {
        await _ambiente.ComClienteAsync("Maria Souza");
        await _ambiente.ComClienteAsync("Ana Lima");
        await _ambiente.ComClienteAsync("Cliente da outra conta", conta: AmbienteDeClientes.OutraConta);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(), CancellationToken.None);

        var pagina = resultado.Valor;
        pagina.Itens.Select(cliente => cliente.Nome.Valor).ShouldBe(["Ana Lima", "Maria Souza"]);
        pagina.Total.ShouldBe(2);
        pagina.Paginacao.Pagina.ShouldBe(1);
        pagina.Paginacao.Tamanho.ShouldBe(100);
    }

    [Fact]
    public async Task Paginacao_e_filtros_chegam_a_consulta()
    {
        foreach (var nome in new[] { "Ana Souza", "Bia Souza", "Caio Souza", "Davi Lima" })
        {
            await _ambiente.ComClienteAsync(nome);
        }

        var porTrecho = await _ambiente.Listar.ExecutarAsync(Filtro(busca: " SOUZA ", pagina: 2, tamanho: 2), CancellationToken.None);
        var porNome = await _ambiente.Listar.ExecutarAsync(Filtro(nome: "davi LIMA"), CancellationToken.None);

        porTrecho.Valor.Itens.Select(cliente => cliente.Nome.Valor).ShouldBe(["Caio Souza"]);
        porTrecho.Valor.Total.ShouldBe(3);
        porTrecho.Valor.Paginacao.Pagina.ShouldBe(2);
        porTrecho.Valor.Paginacao.Tamanho.ShouldBe(2);
        porNome.Valor.Itens.Select(cliente => cliente.Nome.Valor).ShouldBe(["Davi Lima"]);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(100_001, null)]
    public async Task Pagina_fora_da_faixa_e_recusada(int? pagina, int? tamanho)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(pagina: pagina, tamanho: tamanho), CancellationToken.None);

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
        await _ambiente.ComClienteAsync();
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
