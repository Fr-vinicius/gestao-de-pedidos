using System.Net;
using Npgsql;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Clientes;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ExclusaoDeClienteTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const int Simultaneas = 8;

    [Fact]
    public async Task Cliente_com_pedido_nao_e_excluido_e_a_resposta_e_409()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var comPedido = await cliente.CadastrarClienteAsync(sessao);
        var produto = await cliente.CadastrarProdutoAsync(sessao);
        await banco.GravarPedidoAsync(sessao.Conta(), comPedido.Id(), produto.Id());
        var rota = $"/customers/{comPedido.Id()}";

        using var resposta = await cliente.ExcluirAsync(rota, sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Cliente com pedidos não pode ser excluído.",
            codigo: "cliente.com_pedidos");

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        detalhe.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Cliente_com_pedido_continua_podendo_ser_alterado()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var comPedido = await cliente.CadastrarClienteAsync(sessao);
        var produto = await cliente.CadastrarProdutoAsync(sessao);
        await banco.GravarPedidoAsync(sessao.Conta(), comPedido.Id(), produto.Id());

        using var resposta = await cliente.AlterarAsync(
            $"/customers/{comPedido.Id()}",
            sessao.AccessToken,
            new { nome = "Maria S. Lima" });

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        // O pedido guarda o nome do dia da venda: alterar o cadastro não mexe nele.
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var nomeNoPedido = await conexao.UmAsync<string>(
            "select cliente_nome from pedidos.pedidos where cliente_id = @id",
            ("id", comPedido.Id()));
        nomeNoPedido.ShouldBe("Maria Souza");
    }

    [Fact]
    public async Task Exclusoes_simultaneas_do_mesmo_cliente_excluem_uma_vez_e_as_outras_recebem_404()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao);
        var rota = $"/customers/{cadastrado.Id()}";

        var respostas = await Task.WhenAll(
            Enumerable.Range(0, Simultaneas).Select(_ => cliente.ExcluirAsync(rota, sessao.AccessToken)));

        try
        {
            // Sem a fila, duas exclusões leriam o mesmo cliente e a segunda falharia ao gravar, com 500.
            respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.NoContent).ShouldBe(1);
            respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.NotFound).ShouldBe(Simultaneas - 1);
        }
        finally
        {
            Descartar(respostas);
        }
    }

    [Fact]
    public async Task Alteracao_e_exclusao_simultaneas_nunca_respondem_500()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        // A janela é curta: a disputa é repetida para o teste não passar por sorte.
        for (var rodada = 0; rodada < 10; rodada++)
        {
            var cadastrado = await cliente.CadastrarClienteAsync(sessao);
            var rota = $"/customers/{cadastrado.Id()}";

            var alteracao = cliente.AlterarAsync(rota, sessao.AccessToken, new { nome = "Maria S. Lima" });
            var exclusao = cliente.ExcluirAsync(rota, sessao.AccessToken);
            var respostas = await Task.WhenAll(alteracao, exclusao);

            try
            {
                // Quem altera depois da exclusão já não encontra o cliente.
                respostas[0].StatusCode.ShouldBeOneOf(HttpStatusCode.OK, HttpStatusCode.NotFound);
                respostas[1].StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }
            finally
            {
                Descartar(respostas);
            }
        }
    }

    // É o que a criação de pedidos faz: pede a trava do cliente e grava o pedido na mesma transação.
    // A exclusão que chega no meio espera, encontra o pedido e responde 409, sem esbarrar na chave estrangeira.
    [Fact]
    public async Task Exclusao_espera_quem_esta_com_a_trava_do_cliente_e_ve_o_pedido_que_ele_gravou()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao);
        var produto = await cliente.CadastrarProdutoAsync(sessao);
        var trava = $"clientes:cliente:{cadastrado.Id():N}";

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await conexao.ExecutarAsync("select pg_advisory_xact_lock(hashtextextended(@chave, 0))", ("chave", trava));

        var exclusao = cliente.ExcluirAsync($"/customers/{cadastrado.Id()}", sessao.AccessToken);
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        exclusao.IsCompleted.ShouldBeFalse();

        await InserirPedidoAsync(conexao, sessao, cadastrado.Id(), produto.Id());
        await transacao.CommitAsync();

        using var resposta = await exclusao;
        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Cliente com pedidos não pode ser excluído.",
            codigo: "cliente.com_pedidos");
    }

    // A alteração entra na mesma fila: se o cliente é excluído enquanto ela espera, ela já não o encontra.
    [Fact]
    public async Task Alteracao_espera_quem_esta_com_a_trava_do_cliente_e_nao_encontra_o_cliente_excluido()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao);
        var trava = $"clientes:cliente:{cadastrado.Id():N}";

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await conexao.ExecutarAsync("select pg_advisory_xact_lock(hashtextextended(@chave, 0))", ("chave", trava));

        var alteracao = cliente.AlterarAsync($"/customers/{cadastrado.Id()}", sessao.AccessToken, new { nome = "Maria S. Lima" });
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        alteracao.IsCompleted.ShouldBeFalse();

        await conexao.ExecutarAsync("delete from clientes.clientes where id = @id", ("id", cadastrado.Id()));
        await transacao.CommitAsync();

        using var resposta = await alteracao;
        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Cliente não encontrado.", codigo: "cliente.nao_encontrado");
    }

    private static Task InserirPedidoAsync(NpgsqlConnection conexao, SessaoAberta sessao, Guid clienteId, Guid produtoId) =>
        conexao.ExecutarAsync(
            """
            insert into pedidos.pedidos
                (id, conta_id, cliente_id, cliente_nome, produto_id, produto_nome, produto_preco, valor, status, data_criacao, atualizado_em)
            values
                (@id, @conta, @cliente, 'Maria Souza', @produto, 'Curso de Excel', 249.90, 249.90, 'Pendente', now(), now())
            """,
            ("id", Guid.CreateVersion7()),
            ("conta", sessao.Conta().Valor),
            ("cliente", clienteId),
            ("produto", produtoId));

    private static void Descartar(IEnumerable<HttpResponseMessage> respostas)
    {
        foreach (var resposta in respostas)
        {
            resposta.Dispose();
        }
    }
}
