using System.Net;
using Npgsql;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

/// <summary>
/// Pedidos que disputam o mesmo nome ou o mesmo cadastro rodam em fila, pela trava consultiva presa
/// à transação. Nos testes com a trava na mão, quem a segura é o próprio teste.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ConcorrenciaDePedidosTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const int Simultaneos = 8;

    [Fact]
    public async Task Pedidos_simultaneos_com_o_mesmo_nome_novo_criam_um_cliente_e_um_produto_so()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        // Cada um escreve o nome de um jeito: a fila é pelo nome comparado, não pelo texto digitado.
        var respostas = await Task.WhenAll(Enumerable.Range(0, Simultaneos).Select(i => cliente.CriarAsync(
            ApiDePedidosExtensions.Pedidos,
            sessao.AccessToken,
            new { cliente = i % 2 == 0 ? "Maria Souza" : " maria  SOUZA", produto = i % 2 == 0 ? "Curso de Excel" : "CURSO DE EXCEL ", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave())));

        try
        {
            respostas.ShouldAllBe(resposta => resposta.StatusCode == HttpStatusCode.Created);
            var pedidos = await Task.WhenAll(respostas.Select(resposta => resposta.LerJsonAsync()));
            pedidos.Select(pedido => pedido.ClienteId()).Distinct().ShouldHaveSingleItem();
            pedidos.Select(pedido => pedido.ProdutoId()).Distinct().ShouldHaveSingleItem();
        }
        finally
        {
            Descartar(respostas);
        }

        using var clientes = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);
        using var produtos = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);
        (await clientes.LerJsonAsync()).GetArrayLength().ShouldBe(1);
        (await produtos.LerJsonAsync()).GetArrayLength().ShouldBe(1);
    }

    // O cliente cadastrado por outra transação enquanto o pedido esperava a trava do nome é o que o
    // pedido usa: ele busca de novo depois de passar pela trava.
    [Fact]
    public async Task Pedido_em_texto_espera_a_trava_do_nome_do_cliente_e_usa_o_cadastro_feito_enquanto_esperava()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var trava = $"clientes:nome:{sessao.Conta().Valor:N}:maria souza";
        var cadastradoNaEspera = Guid.CreateVersion7();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await SegurarAsync(conexao, trava);

        var pedido = cliente.CriarAsync(
            ApiDePedidosExtensions.Pedidos,
            sessao.AccessToken,
            new { cliente = "MARIA SOUZA", produto = "Curso de Excel", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        pedido.IsCompleted.ShouldBeFalse();

        await conexao.ExecutarAsync(
            "insert into clientes.clientes (id, conta_id, nome, criado_em) values (@id, @conta, 'Maria Souza', now())",
            ("id", cadastradoNaEspera),
            ("conta", sessao.Conta().Valor));
        await transacao.CommitAsync();

        using var resposta = await pedido;
        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await resposta.LerJsonAsync()).ClienteId().ShouldBe(cadastradoNaEspera);
    }

    [Fact]
    public async Task Pedido_em_texto_espera_a_trava_do_nome_do_produto_e_usa_o_cadastro_feito_enquanto_esperava()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var trava = $"catalogo:nome:{sessao.Conta().Valor:N}:curso de excel";
        var cadastradoNaEspera = Guid.CreateVersion7();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await SegurarAsync(conexao, trava);

        var pedido = cliente.CriarAsync(
            ApiDePedidosExtensions.Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "curso de excel", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        pedido.IsCompleted.ShouldBeFalse();

        await conexao.ExecutarAsync(
            "insert into catalogo.produtos (id, conta_id, nome, preco, criado_em) values (@id, @conta, 'Curso de Excel', 99, now())",
            ("id", cadastradoNaEspera),
            ("conta", sessao.Conta().Valor));
        await transacao.CommitAsync();

        using var resposta = await pedido;
        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await resposta.LerJsonAsync()).ProdutoId().ShouldBe(cadastradoNaEspera);
    }

    // Usar o cadastro pede a mesma trava da exclusão: excluído enquanto o pedido esperava, ele já não
    // é encontrado, e ninguém esbarra na chave estrangeira.
    [Theory]
    [InlineData("cliente")]
    [InlineData("produto")]
    public async Task Pedido_por_id_espera_a_trava_do_cadastro_e_nao_encontra_o_que_foi_excluido_enquanto_esperava(string cadastro)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var maria = await cliente.CadastrarClienteAsync(sessao);
        var excel = await cliente.CadastrarProdutoAsync(sessao);
        var (trava, exclusao, titulo) = cadastro == "cliente"
            ? ($"clientes:cliente:{maria.Id():N}", "delete from clientes.clientes where id = @id", "Cliente não encontrado.")
            : ($"catalogo:produto:{excel.Id():N}", "delete from catalogo.produtos where id = @id", "Produto não encontrado.");

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using var transacao = await conexao.BeginTransactionAsync();
        await SegurarAsync(conexao, trava);

        var pedido = cliente.CriarAsync(
            ApiDePedidosExtensions.Pedidos,
            sessao.AccessToken,
            new { cliente_id = maria.Id(), produto_id = excel.Id(), valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());
        await banco.EsperarAlguemNaFilaDaTravaAsync(trava);
        pedido.IsCompleted.ShouldBeFalse();

        await conexao.ExecutarAsync(exclusao, ("id", cadastro == "cliente" ? maria.Id() : excel.Id()));
        await transacao.CommitAsync();

        using var resposta = await pedido;
        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, titulo, $"{cadastro}.nao_encontrado");
    }

    // A janela é curta: a disputa é repetida para o teste não passar por sorte. Ou o pedido chega
    // antes e a exclusão responde 409, ou a exclusão chega antes e o pedido responde 404.
    [Theory]
    [InlineData("/customers")]
    [InlineData("/products")]
    public async Task Pedido_e_exclusao_simultaneos_do_mesmo_cadastro_nunca_respondem_500(string rotaDoCadastro)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        for (var rodada = 0; rodada < 10; rodada++)
        {
            var maria = await cliente.CadastrarClienteAsync(sessao);
            var excel = await cliente.CadastrarProdutoAsync(sessao);
            var excluido = rotaDoCadastro == "/customers" ? maria.Id() : excel.Id();

            var pedido = cliente.CriarAsync(
                ApiDePedidosExtensions.Pedidos,
                sessao.AccessToken,
                new { cliente_id = maria.Id(), produto_id = excel.Id(), valor = 10m },
                ApiDeCadastrosExtensions.NovaChave());
            var exclusao = cliente.ExcluirAsync($"{rotaDoCadastro}/{excluido}", sessao.AccessToken);
            var respostas = await Task.WhenAll(pedido, exclusao);

            try
            {
                (respostas[0].StatusCode, respostas[1].StatusCode).ShouldBeOneOf(
                    (HttpStatusCode.Created, HttpStatusCode.Conflict),
                    (HttpStatusCode.NotFound, HttpStatusCode.NoContent));
            }
            finally
            {
                Descartar(respostas);
            }
        }
    }

    private static Task SegurarAsync(NpgsqlConnection conexao, string trava) =>
        conexao.ExecutarAsync("select pg_advisory_xact_lock(hashtextextended(@chave, 0))", ("chave", trava));

    private static void Descartar(IEnumerable<HttpResponseMessage> respostas)
    {
        foreach (var resposta in respostas)
        {
            resposta.Dispose();
        }
    }
}
