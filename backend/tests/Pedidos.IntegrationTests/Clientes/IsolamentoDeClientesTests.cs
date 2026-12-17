using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Clientes;

/// <summary>A conta B não lista, não lê, não altera e não exclui o que é da conta A. A resposta é sempre 404.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IsolamentoDeClientesTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string NaoEncontrado = "Cliente não encontrado.";
    private const string CodigoDeNaoEncontrado = "cliente.nao_encontrado";

    [Fact]
    public async Task Lista_so_traz_os_clientes_da_propria_conta()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(contaA, "Cliente da conta A");
        await cliente.CadastrarClienteAsync(contaB, "Cliente da conta B");

        using var listaDaB = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, contaB.AccessToken);
        using var buscaDaB = await cliente.ObterAsync("/customers?busca=conta%20A", contaB.AccessToken);
        using var nomeExatoDaB = await cliente.ObterAsync("/customers?nome=Cliente%20da%20conta%20A", contaB.AccessToken);
        using var ordenadaDaB = await cliente.ObterAsync("/customers?ordem=criado_em:asc", contaB.AccessToken);

        (await listaDaB.LerJsonAsync()).Nomes().ShouldBe(["Cliente da conta B"]);
        listaDaB.Header("X-Total-Count").ShouldBe("1");
        (await buscaDaB.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        buscaDaB.Header("X-Total-Count").ShouldBe("0");
        (await nomeExatoDaB.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        (await ordenadaDaB.LerJsonAsync()).Nomes().ShouldBe(["Cliente da conta B"]);
        ordenadaDaB.Header("X-Total-Count").ShouldBe("1");
    }

    [Fact]
    public async Task Detalhe_de_cliente_de_outra_conta_devolve_404()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CadastrarClienteAsync(contaA, "Cliente da conta A", "a@exemplo.com");

        using var resposta = await cliente.ObterAsync($"/customers/{daContaA.Id()}", contaB.AccessToken);

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
        problema.GetRawText().ShouldNotContain("Cliente da conta A");
        problema.GetRawText().ShouldNotContain("a@exemplo.com");
    }

    [Fact]
    public async Task Alteracao_de_cliente_de_outra_conta_devolve_404_e_nao_muda_nada()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CadastrarClienteAsync(contaA, "Cliente da conta A", "a@exemplo.com");
        var rota = $"/customers/{daContaA.Id()}";

        using var resposta = await cliente.AlterarAsync(rota, contaB.AccessToken, new { nome = "Tomado pela conta B" });

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);

        using var detalhe = await cliente.ObterAsync(rota, contaA.AccessToken);
        var gravado = await detalhe.LerJsonAsync();
        gravado.GetProperty("nome").GetString().ShouldBe("Cliente da conta A");
        gravado.GetProperty("email").GetString().ShouldBe("a@exemplo.com");
    }

    [Fact]
    public async Task Exclusao_de_cliente_de_outra_conta_devolve_404_e_o_cliente_continua_la()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CadastrarClienteAsync(contaA, "Cliente da conta A");
        var rota = $"/customers/{daContaA.Id()}";

        using var resposta = await cliente.ExcluirAsync(rota, contaB.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);

        using var detalhe = await cliente.ObterAsync(rota, contaA.AccessToken);
        detalhe.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
