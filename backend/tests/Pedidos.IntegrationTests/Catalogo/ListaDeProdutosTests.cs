using System.Net;
using System.Text.Json;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Catalogo;

/// <summary>Cada teste abre uma conta nova: a lista só tem o que o próprio teste cadastrou.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ListaDeProdutosTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Lista_devolve_um_array_por_nome_sem_diferenciar_maiusculas_e_por_id_no_empate()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarProdutoAsync(sessao, "mouse sem fio");
        var primeiroCurso = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 100m);
        await cliente.CadastrarProdutoAsync(sessao, "Teclado");
        var segundoCurso = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 200m);

        using var resposta = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lista = await resposta.LerJsonAsync();
        lista.ValueKind.ShouldBe(JsonValueKind.Array);
        lista.Nomes().ShouldBe(["Curso de Excel", "Curso de Excel", "mouse sem fio", "Teclado"]);
        lista.EnumerateArray().Take(2).Select(item => item.Id()).ShouldBe([primeiroCurso.Id(), segundoCurso.Id()]);
        lista[0].EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "preco", "criado_em"]);

        resposta.Header("X-Total-Count").ShouldBe("4");
        resposta.Header("X-Pagina").ShouldBe("1");
        resposta.Header("X-Tamanho").ShouldBe("100");
    }

    [Fact]
    public async Task Paginacao_devolve_a_pagina_pedida_e_o_total_de_todas()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        foreach (var nome in new[] { "Webcam", "Teclado", "Mouse", "Fone", "Cabo" })
        {
            await cliente.CadastrarProdutoAsync(sessao, nome);
        }

        using var segunda = await cliente.ObterAsync("/products?pagina=2&tamanho=2", sessao.AccessToken);
        using var depoisDoFim = await cliente.ObterAsync("/products?pagina=4&tamanho=2", sessao.AccessToken);

        (await segunda.LerJsonAsync()).Nomes().ShouldBe(["Mouse", "Teclado"]);
        segunda.Header("X-Total-Count").ShouldBe("5");
        segunda.Header("X-Pagina").ShouldBe("2");
        segunda.Header("X-Tamanho").ShouldBe("2");

        (await depoisDoFim.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        depoisDoFim.Header("X-Total-Count").ShouldBe("5");
    }

    [Theory]
    [InlineData("pagina=0", "pagina", "Página inválida. Use um número de 1 a 100000.")]
    [InlineData("pagina=100001", "pagina", "Página inválida. Use um número de 1 a 100000.")]
    [InlineData("tamanho=0", "tamanho", "Tamanho inválido. Use um número de 1 a 100.")]
    [InlineData("tamanho=101", "tamanho", "Tamanho inválido. Use um número de 1 a 100.")]
    public async Task Paginacao_fora_da_faixa_devolve_400_com_o_erro_no_campo(string query, string campo, string mensagem)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"/products?{query}", sessao.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe([campo]);
        erros.GetProperty(campo)[0].GetString().ShouldBe(mensagem);
    }

    [Fact]
    public async Task Busca_acha_um_trecho_do_nome_e_nome_acha_so_o_nome_inteiro_sem_diferenciar_maiusculas()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel");
        await cliente.CadastrarProdutoAsync(sessao, "CURSO DE EXCEL AVANÇADO");
        await cliente.CadastrarProdutoAsync(sessao, "Teclado");

        using var porTrecho = await cliente.ObterAsync("/products?busca=EXCEL", sessao.AccessToken);
        using var comAcento = await cliente.ObterAsync("/products?busca=avan%C3%A7ado", sessao.AccessToken);
        using var exato = await cliente.ObterAsync("/products?nome=%20curso%20DE%20excel%20", sessao.AccessToken);
        using var filtrada = await cliente.ObterAsync("/products?busca=curso&pagina=2&tamanho=1", sessao.AccessToken);

        (await porTrecho.LerJsonAsync()).Nomes().ShouldBe(["Curso de Excel", "CURSO DE EXCEL AVANÇADO"]);
        porTrecho.Header("X-Total-Count").ShouldBe("2");
        (await comAcento.LerJsonAsync()).Nomes().ShouldBe(["CURSO DE EXCEL AVANÇADO"]);
        (await exato.LerJsonAsync()).Nomes().ShouldBe(["Curso de Excel"]);
        exato.Header("X-Total-Count").ShouldBe("1");
        (await filtrada.LerJsonAsync()).Nomes().ShouldBe(["CURSO DE EXCEL AVANÇADO"]);
        filtrada.Header("X-Total-Count").ShouldBe("2");
    }

    [Fact]
    public async Task Ordem_aceita_cada_campo_da_lista_nas_duas_direcoes()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var bia = (await cliente.CadastrarProdutoAsync(sessao, "Bia", 30m)).Id();
        var ana = (await cliente.CadastrarProdutoAsync(sessao, "ana", 10m)).Id();
        var caio = (await cliente.CadastrarProdutoAsync(sessao, "Caio", 20m)).Id();

        (await IdsAsync(cliente, sessao, "?ordem=nome:asc")).ShouldBe([ana, bia, caio]);
        (await IdsAsync(cliente, sessao, "?ordem=nome:desc")).ShouldBe([caio, bia, ana]);
        (await IdsAsync(cliente, sessao, "?ordem=preco:asc")).ShouldBe([ana, caio, bia]);
        (await IdsAsync(cliente, sessao, "?ordem=preco:desc")).ShouldBe([bia, caio, ana]);
        (await IdsAsync(cliente, sessao, "?ordem=criado_em:asc")).ShouldBe([bia, ana, caio]);
        (await IdsAsync(cliente, sessao, "?ordem=criado_em:desc")).ShouldBe([caio, ana, bia]);
        (await IdsAsync(cliente, sessao, "?ordem=%20")).ShouldBe([ana, bia, caio]);
    }

    [Fact]
    public async Task Em_empate_na_ordem_o_id_desempata_na_mesma_direcao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var primeiro = (await cliente.CadastrarProdutoAsync(sessao, "Teclado", 10m)).Id();
        var segundo = (await cliente.CadastrarProdutoAsync(sessao, "Mouse", 10m)).Id();
        var terceiro = (await cliente.CadastrarProdutoAsync(sessao, "Monitor", 10m)).Id();

        (await IdsAsync(cliente, sessao, "?ordem=preco:asc")).ShouldBe([primeiro, segundo, terceiro]);
        (await IdsAsync(cliente, sessao, "?ordem=preco:desc")).ShouldBe([terceiro, segundo, primeiro]);
    }

    [Fact]
    public async Task Ordem_busca_e_paginacao_valem_juntas_e_o_total_conta_o_que_a_busca_encontrou()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarProdutoAsync(sessao, "Curso A", 30m);
        await cliente.CadastrarProdutoAsync(sessao, "Curso B", 10m);
        await cliente.CadastrarProdutoAsync(sessao, "Curso C", 20m);
        await cliente.CadastrarProdutoAsync(sessao, "Teclado", 5m);

        using var resposta = await cliente.ObterAsync("/products?busca=curso&ordem=preco:asc&pagina=2&tamanho=2", sessao.AccessToken);

        (await resposta.LerJsonAsync()).Nomes().ShouldBe(["Curso A"]);
        resposta.Header("X-Total-Count").ShouldBe("3");
        resposta.Header("X-Pagina").ShouldBe("2");
    }

    [Theory]
    [InlineData("ordem=preco")]
    [InlineData("ordem=preco:DESC")]
    [InlineData("ordem=id:asc")]
    [InlineData("ordem=email:asc")]
    [InlineData("ordem=valor:desc")]
    public async Task Ordem_invalida_devolve_400_com_o_erro_no_parametro(string query)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"/products?{query}", sessao.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe(["ordem"]);
        erros.GetProperty("ordem")[0].GetString()
            .ShouldBe("Ordem inválida. Use campo:direcao, com nome, preco ou criado_em e asc ou desc.");
    }

    private static async Task<Guid[]> IdsAsync(HttpClient cliente, SessaoAberta sessao, string query)
    {
        using var resposta = await cliente.ObterAsync($"{ApiDeCadastrosExtensions.Produtos}{query}", sessao.AccessToken);
        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await resposta.LerJsonAsync()).EnumerateArray().Select(item => item.Id()).ToArray();
    }
}
