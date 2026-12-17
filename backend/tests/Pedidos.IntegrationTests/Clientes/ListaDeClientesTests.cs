using System.Net;
using System.Text.Json;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Clientes;

/// <summary>Cada teste abre uma conta nova: a lista só tem o que o próprio teste cadastrou.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ListaDeClientesTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Lista_devolve_um_array_por_nome_sem_diferenciar_maiusculas_e_por_id_no_empate()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "bruno lima");
        var primeiraAna = await cliente.CadastrarClienteAsync(sessao, "Ana Souza");
        await cliente.CadastrarClienteAsync(sessao, "Carlos Dias");
        var segundaAna = await cliente.CadastrarClienteAsync(sessao, "Ana Souza");

        using var resposta = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var lista = await resposta.LerJsonAsync();
        lista.ValueKind.ShouldBe(JsonValueKind.Array);
        lista.Nomes().ShouldBe(["Ana Souza", "Ana Souza", "bruno lima", "Carlos Dias"]);
        lista.EnumerateArray().Take(2).Select(item => item.Id()).ShouldBe([primeiraAna.Id(), segundaAna.Id()]);
        lista[0].EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "email", "criado_em"]);
    }

    [Fact]
    public async Task Sem_paginacao_a_lista_traz_a_primeira_pagina_de_100_e_os_totais_nos_headers()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Ana Souza");
        await cliente.CadastrarClienteAsync(sessao, "Bruno Lima");

        using var resposta = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);

        resposta.Header("X-Total-Count").ShouldBe("2");
        resposta.Header("X-Pagina").ShouldBe("1");
        resposta.Header("X-Tamanho").ShouldBe("100");
    }

    [Fact]
    public async Task Conta_sem_clientes_devolve_array_vazio_com_total_zero()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await resposta.Content.ReadAsStringAsync()).ShouldBe("[]");
        resposta.Header("X-Total-Count").ShouldBe("0");
    }

    [Fact]
    public async Task Paginacao_devolve_a_pagina_pedida_e_o_total_de_todas()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        foreach (var nome in new[] { "Elisa", "Davi", "Caio", "Bia", "Ana" })
        {
            await cliente.CadastrarClienteAsync(sessao, nome);
        }

        using var segunda = await cliente.ObterAsync("/customers?pagina=2&tamanho=2", sessao.AccessToken);
        using var terceira = await cliente.ObterAsync("/customers?pagina=3&tamanho=2", sessao.AccessToken);
        using var depoisDoFim = await cliente.ObterAsync("/customers?pagina=4&tamanho=2", sessao.AccessToken);

        (await segunda.LerJsonAsync()).Nomes().ShouldBe(["Caio", "Davi"]);
        segunda.Header("X-Total-Count").ShouldBe("5");
        segunda.Header("X-Pagina").ShouldBe("2");
        segunda.Header("X-Tamanho").ShouldBe("2");

        (await terceira.LerJsonAsync()).Nomes().ShouldBe(["Elisa"]);

        depoisDoFim.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await depoisDoFim.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        depoisDoFim.Header("X-Total-Count").ShouldBe("5");
        depoisDoFim.Header("X-Pagina").ShouldBe("4");
    }

    [Theory]
    [InlineData("pagina=0", "pagina", "Página inválida. Use um número de 1 a 100000.")]
    [InlineData("pagina=-1", "pagina", "Página inválida. Use um número de 1 a 100000.")]
    [InlineData("pagina=100001", "pagina", "Página inválida. Use um número de 1 a 100000.")]
    [InlineData("tamanho=0", "tamanho", "Tamanho inválido. Use um número de 1 a 100.")]
    [InlineData("tamanho=101", "tamanho", "Tamanho inválido. Use um número de 1 a 100.")]
    public async Task Paginacao_fora_da_faixa_devolve_400_com_o_erro_no_campo(string query, string campo, string mensagem)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"/customers?{query}", sessao.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe([campo]);
        erros.GetProperty(campo)[0].GetString().ShouldBe(mensagem);
    }

    [Theory]
    [InlineData("pagina=1&tamanho=100")]
    [InlineData("pagina=100000&tamanho=1")]
    public async Task Paginacao_nos_limites_da_faixa_e_aceita(string query)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"/customers?{query}", sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Pagina_que_nao_e_numero_devolve_400()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync("/customers?pagina=dois", sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.BadRequest,
            "Requisição inválida. Conferir o formato do corpo enviado.");
    }

    [Fact]
    public async Task Busca_acha_um_trecho_do_nome_sem_diferenciar_maiusculas()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        await cliente.CadastrarClienteAsync(sessao, "JOÃO DE SOUZA");
        await cliente.CadastrarClienteAsync(sessao, "Pedro Lima");

        using var porTrecho = await cliente.ObterAsync("/customers?busca=%20sOuZ%20", sessao.AccessToken);
        using var comAcento = await cliente.ObterAsync("/customers?busca=jo%C3%A3o", sessao.AccessToken);
        using var semResultado = await cliente.ObterAsync("/customers?busca=silva", sessao.AccessToken);

        (await porTrecho.LerJsonAsync()).Nomes().ShouldBe(["JOÃO DE SOUZA", "Maria Souza"]);
        porTrecho.Header("X-Total-Count").ShouldBe("2");
        (await comAcento.LerJsonAsync()).Nomes().ShouldBe(["JOÃO DE SOUZA"]);
        (await semResultado.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        semResultado.Header("X-Total-Count").ShouldBe("0");
    }

    [Fact]
    public async Task Busca_trata_porcentagem_e_sublinhado_como_texto()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Loja 100% Algodão");
        await cliente.CadastrarClienteAsync(sessao, "Loja_do_Centro");
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza");

        using var porcentagem = await cliente.ObterAsync("/customers?busca=%25", sessao.AccessToken);
        using var sublinhado = await cliente.ObterAsync("/customers?busca=_", sessao.AccessToken);

        (await porcentagem.LerJsonAsync()).Nomes().ShouldBe(["Loja 100% Algodão"]);
        (await sublinhado.LerJsonAsync()).Nomes().ShouldBe(["Loja_do_Centro"]);
    }

    [Fact]
    public async Task Nome_acha_so_o_nome_inteiro_sem_diferenciar_maiusculas()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza Lima");
        await cliente.CadastrarClienteAsync(sessao, "João Souza");

        using var exato = await cliente.ObterAsync("/customers?nome=%20MARIA%20souza%20", sessao.AccessToken);
        using var comAcento = await cliente.ObterAsync("/customers?nome=JO%C3%83O%20SOUZA", sessao.AccessToken);
        using var soUmTrecho = await cliente.ObterAsync("/customers?nome=Maria", sessao.AccessToken);

        (await exato.LerJsonAsync()).Nomes().ShouldBe(["Maria Souza"]);
        exato.Header("X-Total-Count").ShouldBe("1");
        (await comAcento.LerJsonAsync()).Nomes().ShouldBe(["João Souza"]);
        (await soUmTrecho.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Filtros_em_branco_nao_filtram_e_os_filtros_valem_junto_com_a_paginacao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        foreach (var nome in new[] { "Ana Souza", "Bia Souza", "Caio Souza", "Davi Lima" })
        {
            await cliente.CadastrarClienteAsync(sessao, nome);
        }

        using var emBranco = await cliente.ObterAsync("/customers?busca=&nome=%20", sessao.AccessToken);
        using var filtrada = await cliente.ObterAsync("/customers?busca=souza&pagina=2&tamanho=2", sessao.AccessToken);

        (await emBranco.LerJsonAsync()).GetArrayLength().ShouldBe(4);
        (await filtrada.LerJsonAsync()).Nomes().ShouldBe(["Caio Souza"]);
        filtrada.Header("X-Total-Count").ShouldBe("3");
    }

    [Fact]
    public async Task Ordem_aceita_cada_campo_da_lista_nas_duas_direcoes_com_o_sem_email_no_fim()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var bia = (await cliente.CadastrarClienteAsync(sessao, "Bia", "c@exemplo.com")).Id();
        var ana = (await cliente.CadastrarClienteAsync(sessao, "ana")).Id();
        var caio = (await cliente.CadastrarClienteAsync(sessao, "Caio", "A@exemplo.com")).Id();

        (await IdsAsync(cliente, sessao, "?ordem=nome:asc")).ShouldBe([ana, bia, caio]);
        (await IdsAsync(cliente, sessao, "?ordem=nome:desc")).ShouldBe([caio, bia, ana]);
        (await IdsAsync(cliente, sessao, "?ordem=email:asc")).ShouldBe([caio, bia, ana]);
        (await IdsAsync(cliente, sessao, "?ordem=email:desc")).ShouldBe([bia, caio, ana]);
        (await IdsAsync(cliente, sessao, "?ordem=criado_em:asc")).ShouldBe([bia, ana, caio]);
        (await IdsAsync(cliente, sessao, "?ordem=criado_em:desc")).ShouldBe([caio, ana, bia]);
        (await IdsAsync(cliente, sessao, "?ordem=")).ShouldBe([ana, bia, caio]);
    }

    [Fact]
    public async Task Em_empate_na_ordem_o_id_desempata_na_mesma_direcao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var primeira = (await cliente.CadastrarClienteAsync(sessao, "Ana Souza")).Id();
        var segunda = (await cliente.CadastrarClienteAsync(sessao, "ANA SOUZA")).Id();
        var terceira = (await cliente.CadastrarClienteAsync(sessao, "ana souza")).Id();

        (await IdsAsync(cliente, sessao, "?ordem=nome:asc")).ShouldBe([primeira, segunda, terceira]);
        (await IdsAsync(cliente, sessao, "?ordem=nome:desc")).ShouldBe([terceira, segunda, primeira]);
        (await IdsAsync(cliente, sessao, "?ordem=email:desc")).ShouldBe([terceira, segunda, primeira]);
    }

    [Fact]
    public async Task Ordem_busca_e_paginacao_valem_juntas_e_o_total_conta_o_que_a_busca_encontrou()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        foreach (var nome in new[] { "Ana Souza", "Bia Souza", "Caio Souza", "Davi Lima" })
        {
            await cliente.CadastrarClienteAsync(sessao, nome);
        }

        using var resposta = await cliente.ObterAsync("/customers?busca=souza&ordem=nome:desc&pagina=2&tamanho=2", sessao.AccessToken);

        (await resposta.LerJsonAsync()).Nomes().ShouldBe(["Ana Souza"]);
        resposta.Header("X-Total-Count").ShouldBe("3");
        resposta.Header("X-Pagina").ShouldBe("2");
    }

    [Theory]
    [InlineData("ordem=nome")]
    [InlineData("ordem=nome:DESC")]
    [InlineData("ordem=id:asc")]
    [InlineData("ordem=preco:asc")]
    [InlineData("ordem=data_criacao:desc")]
    public async Task Ordem_invalida_devolve_400_com_o_erro_no_parametro(string query)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"/customers?{query}", sessao.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe(["ordem"]);
        erros.GetProperty("ordem")[0].GetString()
            .ShouldBe("Ordem inválida. Use campo:direcao, com nome, email ou criado_em e asc ou desc.");
    }

    private static async Task<Guid[]> IdsAsync(HttpClient cliente, SessaoAberta sessao, string query)
    {
        using var resposta = await cliente.ObterAsync($"{ApiDeCadastrosExtensions.Clientes}{query}", sessao.AccessToken);
        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await resposta.LerJsonAsync()).EnumerateArray().Select(item => item.Id()).ToArray();
    }
}
