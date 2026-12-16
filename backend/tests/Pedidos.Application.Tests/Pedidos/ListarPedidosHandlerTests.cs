using Pedidos.Application.Comum;
using Pedidos.Application.Pedidos.ListarPedidos;
using Pedidos.Application.Tests.Pedidos.Suporte;
using Pedidos.Domain.Pedidos;
using Shouldly;

namespace Pedidos.Application.Tests.Pedidos;

public sealed class ListarPedidosHandlerTests
{
    private readonly AmbienteDePedidos _ambiente = new();

    private static ListarPedidosFiltro Filtro(
        string? status = null,
        string? busca = null,
        string? ordem = null,
        int? pagina = null,
        int? tamanho = null) =>
        new(status, busca, ordem, pagina, tamanho);

    private async Task<Pedido> PedidoAsync(string cliente, string produto, decimal valor)
    {
        _ambiente.Relogio.Advance(TimeSpan.FromMinutes(1));
        return await _ambiente.ComPedidoAsync(cliente, produto, valor);
    }

    [Fact]
    public async Task Sem_filtro_devolve_os_pedidos_da_conta_do_mais_novo_ao_mais_antigo_em_paginas_de_100()
    {
        var antigo = await PedidoAsync("Maria Souza", "Curso de Excel", 10m);
        var novo = await PedidoAsync("João Lima", "Curso de Power BI", 20m);
        await _ambiente.ComPedidoAsync("Cliente da outra conta", "Produto da outra conta", 30m, AmbienteDePedidos.OutraConta);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(), CancellationToken.None);

        var pagina = resultado.Valor;
        pagina.Itens.Select(pedido => pedido.Id).ShouldBe([novo.Id, antigo.Id]);
        pagina.Total.ShouldBe(2);
        pagina.Paginacao.Pagina.ShouldBe(1);
        pagina.Paginacao.Tamanho.ShouldBe(100);

        var primeiro = pagina.Itens[0];
        primeiro.Cliente.Valor.ShouldBe("João Lima");
        primeiro.Produto.Valor.ShouldBe("Curso de Power BI");
        primeiro.Valor.Valor.ShouldBe(20m);
        primeiro.Status.ShouldBe(StatusDoPedido.Pendente);
    }

    [Fact]
    public async Task Status_busca_ordem_e_paginacao_chegam_a_consulta()
    {
        var maria = await PedidoAsync("Maria Souza", "Curso de Excel", 30m);
        await PedidoAsync("João Lima", "Curso de Excel", 10m);
        var ana = await PedidoAsync("Ana Souza", "Mentoria", 20m);
        await PedidoAsync("Bia Souza", "Mentoria", 40m);
        maria.IniciarProcessamento(AmbienteDePedidos.Agora.AddHours(1));
        ana.IniciarProcessamento(AmbienteDePedidos.Agora.AddHours(1));

        var resultado = await _ambiente.Listar.ExecutarAsync(
            Filtro(status: "Processando", busca: " SOUZA ", ordem: "valor:asc", pagina: 2, tamanho: 1),
            CancellationToken.None);

        resultado.Valor.Itens.Select(pedido => pedido.Id).ShouldBe([maria.Id]);
        resultado.Valor.Total.ShouldBe(2);
        resultado.Valor.Paginacao.Pagina.ShouldBe(2);
        resultado.Valor.Paginacao.Tamanho.ShouldBe(1);
    }

    [Fact]
    public async Task Busca_procura_o_trecho_no_nome_do_cliente_e_no_do_produto()
    {
        var doCliente = await PedidoAsync("Maria Excelente", "Mentoria", 10m);
        var doProduto = await PedidoAsync("João Lima", "Curso de Excel", 10m);
        await PedidoAsync("Ana Souza", "Mentoria", 10m);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(busca: "excel"), CancellationToken.None);

        resultado.Valor.Itens.Select(pedido => pedido.Id).ShouldBe([doProduto.Id, doCliente.Id]);
    }

    public static TheoryData<string, string[]> Ordens => new()
    {
        { "data_criacao:asc", ["Bia", "Ana", "Caio"] },
        { "data_criacao:desc", ["Caio", "Ana", "Bia"] },
        { "valor:asc", ["Ana", "Caio", "Bia"] },
        { "valor:desc", ["Bia", "Caio", "Ana"] },
        { "cliente:asc", ["Ana", "Bia", "Caio"] },
        { "cliente:desc", ["Caio", "Bia", "Ana"] },
        { "produto:asc", ["Caio", "Bia", "Ana"] },
        { "produto:desc", ["Ana", "Bia", "Caio"] },
    };

    [Theory]
    [MemberData(nameof(Ordens))]
    public async Task Cada_campo_da_lista_fechada_ordena_nas_duas_direcoes(string ordem, string[] clientes)
    {
        await PedidoAsync("Bia", "b", 30m);
        await PedidoAsync("Ana", "C", 10m);
        await PedidoAsync("Caio", "a", 20m);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Valor.Itens.Select(pedido => pedido.Cliente.Valor).ShouldBe(clientes);
    }

    [Theory]
    [InlineData("pendente")]
    [InlineData("PENDENTE")]
    [InlineData("1")]
    [InlineData("Cancelado")]
    public async Task Status_fora_da_grafia_do_enunciado_e_recusado(string status)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(status: status), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeFiltroDePedidos.StatusInvalido);
    }

    [Theory]
    [InlineData("data_criacao")]
    [InlineData("data_criacao:")]
    [InlineData("data_criacao:DESC")]
    [InlineData("id:asc")]
    [InlineData("status:asc")]
    [InlineData("valor:asc:desc")]
    [InlineData(":asc")]
    public async Task Ordem_fora_do_formato_ou_da_lista_de_campos_e_recusada(string ordem)
    {
        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(ordem: ordem), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeFiltroDePedidos.OrdemInvalida);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("")]
    public async Task Filtros_em_branco_nao_filtram(string branco)
    {
        await PedidoAsync("Maria Souza", "Curso de Excel", 10m);

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(status: branco, busca: branco, ordem: branco), CancellationToken.None);

        resultado.Valor.Total.ShouldBe(1);
    }

    [Fact]
    public async Task Pagina_e_tamanho_fora_da_faixa_sao_recusados()
    {
        var pagina = await _ambiente.Listar.ExecutarAsync(Filtro(pagina: 0), CancellationToken.None);
        var tamanho = await _ambiente.Listar.ExecutarAsync(Filtro(tamanho: 101), CancellationToken.None);

        pagina.Erro.ShouldBe(ErrosDePaginacao.PaginaInvalida);
        tamanho.Erro.ShouldBe(ErrosDePaginacao.TamanhoInvalido);
    }

    [Fact]
    public async Task Sem_conta_na_sessao_e_sessao_invalida()
    {
        _ambiente.Sessao.ContaId = null;

        var resultado = await _ambiente.Listar.ExecutarAsync(Filtro(), CancellationToken.None);

        resultado.Erro.ShouldBe(ErrosDeSessao.Invalida);
    }
}
