using Pedidos.Application.Clientes.ListarClientes;
using Pedidos.Application.Comum;
using Pedidos.Application.Tests.Clientes.Suporte;
using Shouldly;

namespace Pedidos.Application.Tests.Clientes;

public sealed class ListarClientesHandlerTests
{
    private readonly AmbienteDeClientes _ambiente = new();

    private static ListarClientesFiltro Filtro(
        string? busca = null,
        string? nome = null,
        string? ordem = null,
        int? pagina = null,
        int? tamanho = null) =>
        new(busca, nome, ordem, pagina, tamanho);

    private async Task<string> ClienteAsync(string nome, string? email = null)
    {
        _ambiente.Relogio.Advance(TimeSpan.FromMinutes(1));
        return (await _ambiente.ComClienteAsync(nome, email)).Nome.Valor;
    }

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

    public static TheoryData<string, string[]> Ordens => new()
    {
        { "nome:asc", ["ana", "Bia", "Caio"] },
        { "nome:desc", ["Caio", "Bia", "ana"] },
        { "email:asc", ["Caio", "Bia", "ana"] },
        { "email:desc", ["Bia", "Caio", "ana"] },
        { "criado_em:asc", ["Bia", "ana", "Caio"] },
        { "criado_em:desc", ["Caio", "ana", "Bia"] },
    };

    [Theory]
    [MemberData(nameof(Ordens))]
    public async Task Cada_campo_da_lista_fechada_ordena_nas_duas_direcoes_com_o_sem_email_no_fim(string ordem, string[] nomes)
    {
        await ClienteAsync("Bia", "c@exemplo.com");
        await ClienteAsync("ana");
        await ClienteAsync("Caio", "a@exemplo.com");

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Valor.Itens.Select(cliente => cliente.Nome.Valor).ShouldBe(nomes);
    }

    [Fact]
    public async Task Em_empate_o_id_desempata_na_mesma_direcao()
    {
        var primeira = await _ambiente.ComClienteAsync("Ana");
        var segunda = await _ambiente.ComClienteAsync("ANA");

        var crescente = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: "nome:asc"), CancellationToken.None);
        var decrescente = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: "nome:desc"), CancellationToken.None);

        crescente.Valor.Itens.Select(cliente => cliente.Id).ShouldBe([primeira.Id, segunda.Id]);
        decrescente.Valor.Itens.Select(cliente => cliente.Id).ShouldBe([segunda.Id, primeira.Id]);
    }

    [Theory]
    [InlineData("nome")]
    [InlineData("nome:")]
    [InlineData("nome:DESC")]
    [InlineData("id:asc")]
    [InlineData("criadoEm:asc")]
    [InlineData("preco:asc")]
    [InlineData("nome:asc:desc")]
    [InlineData(":asc")]
    public async Task Ordem_fora_do_formato_ou_da_lista_de_campos_e_recusada(string ordem)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeFiltroDeClientes.OrdemInvalida);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Sem_ordem_a_lista_sai_por_nome_de_a_a_z(string? ordem)
    {
        await ClienteAsync("Caio");
        await ClienteAsync("ana");
        await ClienteAsync("Bia");

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Valor.Itens.Select(cliente => cliente.Nome.Valor).ShouldBe(["ana", "Bia", "Caio"]);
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
