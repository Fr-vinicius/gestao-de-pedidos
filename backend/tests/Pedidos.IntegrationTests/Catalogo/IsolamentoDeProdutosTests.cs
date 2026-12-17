using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Catalogo;

/// <summary>A conta B não lista, não lê, não altera e não exclui o que é da conta A. A resposta é sempre 404.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IsolamentoDeProdutosTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string NaoEncontrado = "Produto não encontrado.";
    private const string CodigoDeNaoEncontrado = "produto.nao_encontrado";

    [Fact]
    public async Task Lista_so_traz_os_produtos_da_propria_conta()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarProdutoAsync(contaA, "Produto da conta A");
        await cliente.CadastrarProdutoAsync(contaB, "Produto da conta B");

        using var listaDaB = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, contaB.AccessToken);
        using var buscaDaB = await cliente.ObterAsync("/products?busca=conta%20A", contaB.AccessToken);
        using var nomeExatoDaB = await cliente.ObterAsync("/products?nome=Produto%20da%20conta%20A", contaB.AccessToken);
        using var ordenadaDaB = await cliente.ObterAsync("/products?ordem=preco:desc", contaB.AccessToken);

        (await listaDaB.LerJsonAsync()).Nomes().ShouldBe(["Produto da conta B"]);
        listaDaB.Header("X-Total-Count").ShouldBe("1");
        (await buscaDaB.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        buscaDaB.Header("X-Total-Count").ShouldBe("0");
        (await nomeExatoDaB.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        (await ordenadaDaB.LerJsonAsync()).Nomes().ShouldBe(["Produto da conta B"]);
        ordenadaDaB.Header("X-Total-Count").ShouldBe("1");
    }

    [Fact]
    public async Task Detalhe_de_produto_de_outra_conta_devolve_404()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CadastrarProdutoAsync(contaA, "Produto da conta A");

        using var resposta = await cliente.ObterAsync($"/products/{daContaA.Id()}", contaB.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
        problema.GetRawText().ShouldNotContain("Produto da conta A");
    }

    [Fact]
    public async Task Alteracao_de_produto_de_outra_conta_devolve_404_e_nao_muda_nada()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CadastrarProdutoAsync(contaA, "Produto da conta A", 249.90m);
        var rota = $"/products/{daContaA.Id()}";

        using var resposta = await cliente.AlterarAsync(rota, contaB.AccessToken, new { nome = "Tomado pela conta B", preco = 1 });

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);

        using var detalhe = await cliente.ObterAsync(rota, contaA.AccessToken);
        var gravado = await detalhe.LerJsonAsync();
        gravado.GetProperty("nome").GetString().ShouldBe("Produto da conta A");
        gravado.GetProperty("preco").GetDecimal().ShouldBe(249.90m);
    }

    [Fact]
    public async Task Exclusao_de_produto_de_outra_conta_devolve_404_e_o_produto_continua_la()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CadastrarProdutoAsync(contaA, "Produto da conta A");
        var rota = $"/products/{daContaA.Id()}";

        using var resposta = await cliente.ExcluirAsync(rota, contaB.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);

        using var detalhe = await cliente.ObterAsync(rota, contaA.AccessToken);
        detalhe.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
