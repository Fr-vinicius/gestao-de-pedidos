using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Catalogo;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ExclusaoDeProdutoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const int Simultaneas = 8;

    [Fact]
    public async Task Produto_com_pedido_nao_e_excluido_e_a_resposta_e_409()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var comprador = await cliente.CadastrarClienteAsync(sessao);
        var comPedido = await cliente.CadastrarProdutoAsync(sessao);
        await banco.GravarPedidoAsync(sessao.Conta(), comprador.Id(), comPedido.Id());
        var rota = $"/products/{comPedido.Id()}";

        using var resposta = await cliente.ExcluirAsync(rota, sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Produto com pedidos não pode ser excluído.",
            codigo: "produto.com_pedidos");

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        detalhe.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Produto_com_pedido_continua_podendo_ser_alterado_e_o_pedido_guarda_o_preco_da_venda()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var comprador = await cliente.CadastrarClienteAsync(sessao);
        var comPedido = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 249.90m);
        await banco.GravarPedidoAsync(sessao.Conta(), comprador.Id(), comPedido.Id());

        using var resposta = await cliente.AlterarAsync(
            $"/products/{comPedido.Id()}",
            sessao.AccessToken,
            new { nome = "Curso de Excel Avançado", preco = 399m });

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var precoNoPedido = await conexao.UmAsync<decimal>(
            "select produto_preco from pedidos.pedidos where produto_id = @id",
            ("id", comPedido.Id()));
        precoNoPedido.ShouldBe(249.90m);
    }

    [Fact]
    public async Task Exclusoes_simultaneas_do_mesmo_produto_excluem_uma_vez_e_as_outras_recebem_404()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao);
        var rota = $"/products/{cadastrado.Id()}";

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, Simultaneas).Select(_ => cliente.ExcluirAsync(rota, sessao.AccessToken)));

        try
        {
            // Sem a fila, duas exclusões leriam o mesmo produto e a segunda falharia ao gravar, com 500.
            respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.NoContent).ShouldBe(1);
            respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.NotFound).ShouldBe(Simultaneas - 1);
        }
        finally
        {
            foreach (var resposta in respostas)
            {
                resposta.Dispose();
            }
        }
    }

    // É o que a criação de pedidos faz: pede a trava do produto e grava o pedido na mesma transação.
    // A exclusão que chega no meio espera, encontra o pedido e responde 409, sem esbarrar na chave estrangeira.
    [Fact]
    public async Task Exclusao_espera_quem_esta_com_a_trava_do_produto_e_ve_o_pedido_que_ele_gravou()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var comprador = await cliente.CadastrarClienteAsync(sessao);
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao);
        var trava = $"catalogo:produto:{cadastrado.Id():N}";

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await conexao.ExecutarAsync("select pg_advisory_xact_lock(hashtextextended(@chave, 0))", ("chave", trava));

        var exclusao = cliente.ExcluirAsync($"/products/{cadastrado.Id()}", sessao.AccessToken);
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        exclusao.IsCompleted.ShouldBeFalse();

        await conexao.ExecutarAsync(
            """
            insert into pedidos.pedidos
                (id, conta_id, cliente_id, cliente_nome, produto_id, produto_nome, produto_preco, valor, status, data_criacao, atualizado_em)
            values
                (@id, @conta, @cliente, 'Maria Souza', @produto, 'Curso de Excel', 249.90, 249.90, 'Pendente', now(), now())
            """,
            ("id", Guid.CreateVersion7()),
            ("conta", sessao.Conta().Valor),
            ("cliente", comprador.Id()),
            ("produto", cadastrado.Id()));
        await transacao.CommitAsync();

        using var resposta = await exclusao;
        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Produto com pedidos não pode ser excluído.",
            codigo: "produto.com_pedidos");
    }

    // A alteração entra na mesma fila: se o produto é excluído enquanto ela espera, ela já não o encontra.
    [Fact]
    public async Task Alteracao_espera_quem_esta_com_a_trava_do_produto_e_nao_encontra_o_produto_excluido()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao);
        var trava = $"catalogo:produto:{cadastrado.Id():N}";

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await conexao.ExecutarAsync("select pg_advisory_xact_lock(hashtextextended(@chave, 0))", ("chave", trava));

        var alteracao = cliente.AlterarAsync(
            $"/products/{cadastrado.Id()}",
            sessao.AccessToken,
            new { nome = "Curso de Excel Avançado", preco = 399m });
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        alteracao.IsCompleted.ShouldBeFalse();

        await conexao.ExecutarAsync("delete from catalogo.produtos where id = @id", ("id", cadastrado.Id()));
        await transacao.CommitAsync();

        using var resposta = await alteracao;
        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Produto não encontrado.", codigo: "produto.nao_encontrado");
    }
}
