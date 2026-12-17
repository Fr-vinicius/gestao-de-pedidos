using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

/// <summary>Obrigatório 9: a conta A não lê, não lista e não referencia nada da conta B, pela API.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IsolamentoDePedidosTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Conta_nao_le_o_pedido_de_outra_conta_e_recebe_404()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaB = await cliente.CriarPedidoEmTextoAsync(contaB);

        using var resposta = await cliente.ObterAsync($"/orders/{daContaB.Id()}", contaA.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Pedido não encontrado.", "pedido.nao_encontrado");
    }

    [Fact]
    public async Task Conta_nao_lista_nem_conta_os_pedidos_de_outra_conta()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var daContaA = await cliente.CriarPedidoEmTextoAsync(contaA, "Cliente da A", "Produto da A");
        await cliente.CriarPedidoEmTextoAsync(contaB, "Cliente da B", "Produto da B");
        await cliente.CriarPedidoEmTextoAsync(contaB, "Cliente da B", "Produto da B");

        using var lista = await cliente.ObterAsync(ApiDePedidosExtensions.Pedidos, contaA.AccessToken);
        using var busca = await cliente.ObterAsync($"{ApiDePedidosExtensions.Pedidos}?busca=da%20b", contaA.AccessToken);
        using var resumo = await cliente.ObterAsync(ApiDePedidosExtensions.Resumo, contaA.AccessToken);

        lista.Header("X-Total-Count").ShouldBe("1");
        (await lista.LerJsonAsync()).Ids().ShouldBe([daContaA.Id()]);
        busca.Header("X-Total-Count").ShouldBe("0");
        (await resumo.LerJsonAsync()).GetProperty("pendente").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Conta_nao_cria_pedido_com_o_cliente_ou_o_produto_de_outra_conta_e_recebe_404()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var clienteDaB = await cliente.CadastrarClienteAsync(contaB);
        var produtoDaB = await cliente.CadastrarProdutoAsync(contaB);

        using var comClienteDaB = await cliente.CriarAsync(
            ApiDePedidosExtensions.Pedidos,
            contaA.AccessToken,
            new { cliente_id = clienteDaB.Id(), produto = "Curso de Excel", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());
        using var comProdutoDaB = await cliente.CriarAsync(
            ApiDePedidosExtensions.Pedidos,
            contaA.AccessToken,
            new { cliente = "Maria Souza", produto_id = produtoDaB.Id(), valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());

        await comClienteDaB.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Cliente não encontrado.", "cliente.nao_encontrado");
        await comProdutoDaB.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Produto não encontrado.", "produto.nao_encontrado");

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        (await conexao.UmAsync<long>("select count(*) from pedidos.pedidos where conta_id = @conta", ("conta", contaA.Conta().Valor)))
            .ShouldBe(0);
    }

    // O mesmo nome nas duas contas: o pedido em texto da conta A cadastra na própria conta, e a conta B
    // não ganha nem perde cadastro.
    [Fact]
    public async Task Pedido_em_texto_com_o_nome_de_um_cadastro_de_outra_conta_cadastra_na_propria_conta()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var clienteDaB = await cliente.CadastrarClienteAsync(contaB, "Maria Souza");
        var produtoDaB = await cliente.CadastrarProdutoAsync(contaB, "Curso de Excel");

        var pedido = await cliente.CriarPedidoEmTextoAsync(contaA);

        pedido.ClienteId().ShouldNotBe(clienteDaB.Id());
        pedido.ProdutoId().ShouldNotBe(produtoDaB.Id());

        using var clientesDaA = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, contaA.AccessToken);
        using var clientesDaB = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, contaB.AccessToken);
        using var produtosDaB = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, contaB.AccessToken);
        (await clientesDaA.LerJsonAsync()).Ids().ShouldBe([pedido.ClienteId()]);
        (await clientesDaB.LerJsonAsync()).Ids().ShouldBe([clienteDaB.Id()]);
        (await produtosDaB.LerJsonAsync()).Ids().ShouldBe([produtoDaB.Id()]);
    }
}
