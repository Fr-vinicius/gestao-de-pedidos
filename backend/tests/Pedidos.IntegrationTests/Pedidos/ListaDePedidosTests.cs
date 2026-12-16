using System.Net;
using System.Text.Json;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ListaDePedidosTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Pedidos = ApiDePedidosExtensions.Pedidos;

    [Fact]
    public async Task Lista_sem_parametros_devolve_um_array_com_os_pedidos_da_conta_do_mais_novo_ao_mais_antigo()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var outraConta = await cliente.AbrirSessaoAsync();
        var primeiro = await CriarAsync(cliente, sessao, "Maria Souza", "Curso de Excel", 249.9m);
        var segundo = await CriarAsync(cliente, sessao, "João Lima", "Curso de Power BI", 399m);
        await cliente.CriarPedidoEmTextoAsync(outraConta);

        using var resposta = await cliente.ObterAsync(Pedidos, sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        resposta.Header("X-Total-Count").ShouldBe("2");
        resposta.Header("X-Pagina").ShouldBe("1");
        resposta.Header("X-Tamanho").ShouldBe("100");

        // Cada item é, letra por letra, o pedido como o POST o devolveu.
        var lista = await resposta.LerJsonAsync();
        lista.ValueKind.ShouldBe(JsonValueKind.Array);
        lista.EnumerateArray().Select(item => item.GetRawText()).ShouldBe([segundo.Texto, primeiro.Texto]);
    }

    [Fact]
    public async Task Filtro_por_status_usa_a_grafia_do_enunciado()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var pendente = await CriarAsync(cliente, sessao, "Maria Souza", "Curso de Excel", 10m);
        var processando = await CriarAsync(cliente, sessao, "Maria Souza", "Curso de Excel", 20m);
        var finalizado = await CriarAsync(cliente, sessao, "Maria Souza", "Curso de Excel", 30m);
        await banco.AvancarPedidoAsync(sessao.Conta(), processando.Id, finalizar: false);
        await banco.AvancarPedidoAsync(sessao.Conta(), finalizado.Id, finalizar: true);

        (await IdsAsync(cliente, sessao, "?status=Pendente")).ShouldBe([pendente.Id]);
        (await IdsAsync(cliente, sessao, "?status=Processando")).ShouldBe([processando.Id]);
        (await IdsAsync(cliente, sessao, "?status=Finalizado")).ShouldBe([finalizado.Id]);

        using var resposta = await cliente.ObterAsync($"{Pedidos}?status=Finalizado", sessao.AccessToken);
        resposta.Header("X-Total-Count").ShouldBe("1");
        (await resposta.LerJsonAsync())[0].GetProperty("status").GetString().ShouldBe("Finalizado");
    }

    [Fact]
    public async Task Busca_procura_o_trecho_no_nome_do_cliente_e_no_do_produto_guardados_no_pedido()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var doCliente = await CriarAsync(cliente, sessao, "Maria Excelência", "Mentoria", 10m);
        var doProduto = await CriarAsync(cliente, sessao, "João Lima", "Curso de Excel", 10m);
        await CriarAsync(cliente, sessao, "Ana Souza", "Mentoria", 10m);

        (await IdsAsync(cliente, sessao, "?busca=EXCEL")).ShouldBe([doProduto.Id, doCliente.Id]);

        // O pedido guarda o nome do dia da venda: renomear o cadastro não muda o que a busca encontra.
        await cliente.AlterarAsync($"/products/{doProduto.ProdutoId}", sessao.AccessToken, new { nome = "Planilhas", preco = 10m });
        (await IdsAsync(cliente, sessao, "?busca=excel")).ShouldBe([doProduto.Id, doCliente.Id]);
        (await IdsAsync(cliente, sessao, "?busca=planilhas")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Ordem_aceita_cada_campo_da_lista_nas_duas_direcoes()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var bia = await CriarAsync(cliente, sessao, "Bia", "b", 30m);
        var ana = await CriarAsync(cliente, sessao, "ana", "C", 10m);
        var caio = await CriarAsync(cliente, sessao, "Caio", "a", 20m);

        (await IdsAsync(cliente, sessao, "?ordem=data_criacao:asc")).ShouldBe([bia.Id, ana.Id, caio.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=data_criacao:desc")).ShouldBe([caio.Id, ana.Id, bia.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=valor:asc")).ShouldBe([ana.Id, caio.Id, bia.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=valor:desc")).ShouldBe([bia.Id, caio.Id, ana.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=cliente:asc")).ShouldBe([ana.Id, bia.Id, caio.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=cliente:desc")).ShouldBe([caio.Id, bia.Id, ana.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=produto:asc")).ShouldBe([caio.Id, bia.Id, ana.Id]);
        (await IdsAsync(cliente, sessao, "?ordem=produto:desc")).ShouldBe([ana.Id, bia.Id, caio.Id]);
    }

    [Fact]
    public async Task Filtros_ordem_e_paginacao_valem_juntos_e_os_headers_contam_o_que_os_filtros_encontraram()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var valores = new[] { 50m, 10m, 40m, 20m, 30m };
        var souza = new List<Criado>();
        foreach (var valor in valores)
        {
            souza.Add(await CriarAsync(cliente, sessao, "Maria Souza", "Curso de Excel", valor));
        }

        await CriarAsync(cliente, sessao, "João Lima", "Curso de Excel", 15m);

        using var resposta = await cliente.ObterAsync($"{Pedidos}?busca=souza&ordem=valor:asc&pagina=2&tamanho=2", sessao.AccessToken);

        resposta.Header("X-Total-Count").ShouldBe("5");
        resposta.Header("X-Pagina").ShouldBe("2");
        resposta.Header("X-Tamanho").ShouldBe("2");
        (await resposta.LerJsonAsync()).EnumerateArray().Select(item => item.GetProperty("valor").GetDecimal()).ShouldBe([30m, 40m]);

        using var depoisDaUltima = await cliente.ObterAsync($"{Pedidos}?busca=souza&pagina=4&tamanho=2", sessao.AccessToken);
        depoisDaUltima.Header("X-Total-Count").ShouldBe("5");
        (await depoisDaUltima.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Filtros_em_branco_nao_filtram()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await CriarAsync(cliente, sessao, "Maria Souza", "Curso de Excel", 10m);

        (await IdsAsync(cliente, sessao, "?status=&busca=%20&ordem=")).Length.ShouldBe(1);
    }

    public static TheoryData<string, string, string> FiltrosInvalidos => new()
    {
        { "?status=pendente", "status", "Status inválido. Use Pendente, Processando ou Finalizado." },
        { "?status=Cancelado", "status", "Status inválido. Use Pendente, Processando ou Finalizado." },
        { "?ordem=valor", "ordem", "Ordem inválida. Use campo:direcao, com data_criacao, valor, cliente ou produto e asc ou desc." },
        { "?ordem=id:asc", "ordem", "Ordem inválida. Use campo:direcao, com data_criacao, valor, cliente ou produto e asc ou desc." },
        { "?ordem=valor:DESC", "ordem", "Ordem inválida. Use campo:direcao, com data_criacao, valor, cliente ou produto e asc ou desc." },
        { "?pagina=0", "pagina", "Página inválida. Use um número de 1 a 100000." },
        { "?tamanho=101", "tamanho", "Tamanho inválido. Use um número de 1 a 100." },
    };

    [Theory]
    [MemberData(nameof(FiltrosInvalidos))]
    public async Task Filtro_invalido_devolve_400_com_o_erro_no_parametro(string query, string campo, string mensagem)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"{Pedidos}{query}", sessao.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe([campo]);
        erros.GetProperty(campo)[0].GetString().ShouldBe(mensagem);
    }

    public static TheoryData<string, string> Rotas => new()
    {
        { "POST", Pedidos },
        { "GET", Pedidos },
        { "GET", "/orders/0193f6a2-0000-7000-8000-000000000001" },
        { "GET", ApiDePedidosExtensions.Resumo },
    };

    [Theory]
    [MemberData(nameof(Rotas))]
    public async Task Sem_token_toda_rota_devolve_401(string metodo, string rota)
    {
        using var cliente = fabrica.CreateClient();
        using var corpo = System.Net.Http.Json.JsonContent.Create(new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 10m });

        using var resposta = await cliente.EnviarAsync(
            new HttpMethod(metodo),
            rota,
            accessToken: null,
            metodo is "POST" ? corpo : null,
            metodo is "POST" ? ApiDeCadastrosExtensions.NovaChave() : null);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão ausente ou expirada. Entrar novamente para continuar.");
    }

    private static async Task<Criado> CriarAsync(HttpClient cliente, SessaoAberta sessao, string nomeDoCliente, string nomeDoProduto, decimal valor)
    {
        var pedido = await cliente.CriarPedidoEmTextoAsync(sessao, nomeDoCliente, nomeDoProduto, valor);
        return new Criado(pedido.Id(), pedido.ProdutoId(), pedido.GetRawText());
    }

    private static async Task<Guid[]> IdsAsync(HttpClient cliente, SessaoAberta sessao, string query)
    {
        using var resposta = await cliente.ObterAsync($"{Pedidos}{query}", sessao.AccessToken);
        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        return (await resposta.LerJsonAsync()).Ids();
    }

    private sealed record Criado(Guid Id, Guid ProdutoId, string Texto);
}
