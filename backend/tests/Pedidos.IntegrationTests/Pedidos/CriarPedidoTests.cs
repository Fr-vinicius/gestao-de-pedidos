using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

[Collection(ColecaoDeBanco.Nome)]
public sealed class CriarPedidoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Pedidos = ApiDePedidosExtensions.Pedidos;
    private const string DadosInvalidos = "Dados inválidos.";

    [Fact]
    public async Task Pedido_em_texto_devolve_201_com_o_location_e_o_pedido_pendente()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var antes = DateTimeOffset.UtcNow;

        using var resposta = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 249.9m },
            ApiDeCadastrosExtensions.NovaChave());

        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        resposta.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        var corpo = await resposta.LerJsonAsync();
        resposta.Headers.Location.ShouldNotBeNull().OriginalString.ShouldBe($"/orders/{corpo.Id()}");
        corpo.EnumerateObject().Select(campo => campo.Name)
            .ShouldBe(["id", "cliente", "produto", "cliente_id", "produto_id", "valor", "status", "data_criacao"]);
        corpo.Id().Version.ShouldBe(7);
        corpo.GetProperty("cliente").GetString().ShouldBe("Maria Souza");
        corpo.GetProperty("produto").GetString().ShouldBe("Curso de Excel");
        corpo.GetProperty("valor").GetRawText().ShouldBe("249.90");
        corpo.GetProperty("status").GetString().ShouldBe("Pendente");
        corpo.GetProperty("data_criacao").GetString().ShouldNotBeNull().ShouldMatch(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$");
        corpo.GetProperty("data_criacao").GetDateTimeOffset().ShouldBe(antes, TimeSpan.FromMinutes(1));
    }

    // Obrigatório 1: o pedido, a primeira linha do histórico e a mensagem do outbox saem da mesma gravação.
    [Fact]
    public async Task Criar_pedido_grava_o_pedido_o_historico_e_a_mensagem_OrderCreated_na_mesma_transacao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 199.9m },
            ApiDeCadastrosExtensions.NovaChave());
        var pedido = await resposta.LerJsonAsync();

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var transacoes = await conexao.ListarAsync<string>(
            """
            select xmin::text from pedidos.pedidos where id = @pedido
            union
            select xmin::text from pedidos.historico_status_pedido where pedido_id = @pedido
            union
            select xmin::text from plataforma.outbox_mensagens where correlation_id = @pedido
            """,
            ("pedido", pedido.Id()));
        transacoes.ShouldHaveSingleItem();

        var historico = await conexao.ListarAsync<string>(
            "select coalesce(status_anterior, '-') || '>' || status_novo from pedidos.historico_status_pedido where pedido_id = @pedido",
            ("pedido", pedido.Id()));
        historico.ShouldBe(["->Pendente"]);

        var mensagem = await conexao.UmAsync<string>(
            """
            select tipo || '|' || versao || '|' || correlation_id || '|' || conta_id || '|' || (enviada_em is null) || '|' || payload::text
            from plataforma.outbox_mensagens
            where correlation_id = @pedido
            """,
            ("pedido", pedido.Id()));
        var partes = mensagem.Split('|', 6);
        partes[..5].ShouldBe(["OrderCreated", "1", pedido.Id().ToString(), sessao.Conta().Valor.ToString(), "true"]);

        using var documento = JsonDocument.Parse(partes[5]);
        var corpoDaMensagem = documento.RootElement;
        corpoDaMensagem.EnumerateObject().Select(campo => campo.Name)
            .ShouldBe(["event_type", "correlation_id", "versao", "pedido_id", "conta_id", "valor", "data_criacao"], ignoreOrder: true);
        corpoDaMensagem.GetProperty("event_type").GetString().ShouldBe("OrderCreated");
        corpoDaMensagem.GetProperty("correlation_id").GetGuid().ShouldBe(pedido.Id());
        corpoDaMensagem.GetProperty("pedido_id").GetGuid().ShouldBe(pedido.Id());
        corpoDaMensagem.GetProperty("conta_id").GetGuid().ShouldBe(sessao.Conta().Valor);
        corpoDaMensagem.GetProperty("versao").GetInt32().ShouldBe(1);
        corpoDaMensagem.GetProperty("valor").GetDecimal().ShouldBe(199.90m);
        corpoDaMensagem.GetProperty("data_criacao").GetString().ShouldNotBeNull().ShouldEndWith("Z");
        corpoDaMensagem.GetProperty("data_criacao").GetDateTimeOffset()
            .ShouldBe(pedido.GetProperty("data_criacao").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task Pedido_em_texto_com_nomes_novos_cadastra_o_cliente_sem_email_e_o_produto_com_o_preco_igual_ao_valor()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var pedido = await cliente.CriarPedidoEmTextoAsync(sessao, " Maria Souza ", " Curso de Excel ", 199.9m);

        using var clienteCriado = await cliente.ObterAsync($"/customers/{pedido.ClienteId()}", sessao.AccessToken);
        using var produtoCriado = await cliente.ObterAsync($"/products/{pedido.ProdutoId()}", sessao.AccessToken);
        var doCliente = await clienteCriado.LerJsonAsync();
        var doProduto = await produtoCriado.LerJsonAsync();

        doCliente.GetProperty("nome").GetString().ShouldBe("Maria Souza");
        doCliente.GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);
        doProduto.GetProperty("nome").GetString().ShouldBe("Curso de Excel");
        doProduto.GetProperty("preco").GetRawText().ShouldBe("199.90");
        pedido.GetProperty("cliente").GetString().ShouldBe("Maria Souza");
        pedido.GetProperty("produto").GetString().ShouldBe("Curso de Excel");

        // O cadastro nasce na mesma transação do pedido.
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var transacoes = await conexao.ListarAsync<string>(
            """
            select xmin::text from pedidos.pedidos where id = @pedido
            union
            select xmin::text from clientes.clientes where id = @cliente
            union
            select xmin::text from catalogo.produtos where id = @produto
            """,
            ("pedido", pedido.Id()),
            ("cliente", pedido.ClienteId()),
            ("produto", pedido.ProdutoId()));
        transacoes.ShouldHaveSingleItem();
    }

    // A busca ignora maiúsculas e espaços, e o pedido guarda o nome do cadastro, não o digitado. O cadastro
    // já foi guardado com um espaço só entre as palavras.
    [Fact]
    public async Task Pedido_em_texto_usa_o_cadastro_que_ja_existe_com_o_nome_e_nao_duplica()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var maria = await cliente.CadastrarClienteAsync(sessao, "Maria  Souza", "maria@exemplo.com");
        var excel = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 300m);

        var pedido = await cliente.CriarPedidoEmTextoAsync(sessao, "  maria souza ", "CURSO   DE EXCEL", 249.9m);

        pedido.ClienteId().ShouldBe(maria.Id());
        pedido.ProdutoId().ShouldBe(excel.Id());
        pedido.GetProperty("cliente").GetString().ShouldBe("Maria Souza");
        pedido.GetProperty("produto").GetString().ShouldBe("Curso de Excel");
        pedido.GetProperty("valor").GetRawText().ShouldBe("249.90");

        using var clientes = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);
        using var produtos = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);
        (await clientes.LerJsonAsync()).GetArrayLength().ShouldBe(1);
        (await produtos.LerJsonAsync()).GetArrayLength().ShouldBe(1);

        // O preço do dia da venda fica no pedido, ao lado do valor cobrado.
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var precos = await conexao.UmAsync<string>(
            "select produto_preco || '|' || valor from pedidos.pedidos where id = @id",
            ("id", pedido.Id()));
        precos.ShouldBe("300.00|249.90");
    }

    public static TheoryData<bool, bool> Formas => new()
    {
        { false, false },
        { false, true },
        { true, false },
        { true, true },
    };

    [Theory]
    [MemberData(nameof(Formas))]
    public async Task Cliente_e_produto_em_texto_ou_por_id_em_qualquer_combinacao(bool clientePorId, bool produtoPorId)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var maria = await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        var excel = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel");

        var corpo = new JsonObject { ["valor"] = 10m };
        corpo[clientePorId ? "cliente_id" : "cliente"] = clientePorId ? JsonValue.Create(maria.Id()) : JsonValue.Create("Maria Souza");
        corpo[produtoPorId ? "produto_id" : "produto"] = produtoPorId ? JsonValue.Create(excel.Id()) : JsonValue.Create("Curso de Excel");

        var pedido = await cliente.CriarPedidoAsync(sessao, corpo);

        pedido.ClienteId().ShouldBe(maria.Id());
        pedido.ProdutoId().ShouldBe(excel.Id());
        pedido.GetProperty("cliente").GetString().ShouldBe("Maria Souza");
        pedido.GetProperty("produto").GetString().ShouldBe("Curso de Excel");
    }

    [Fact]
    public async Task Nome_de_cliente_com_mais_de_um_cadastro_devolve_422_com_os_candidatos_da_conta_e_nao_cria_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var outraConta = await cliente.AbrirSessaoAsync();
        var primeira = await cliente.CadastrarClienteAsync(sessao, "Maria Souza", "maria@exemplo.com");
        var segunda = await cliente.CadastrarClienteAsync(sessao, "maria souza");
        await cliente.CadastrarClienteAsync(outraConta, "Maria Souza");

        using var resposta = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "Produto novo", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(
            HttpStatusCode.UnprocessableEntity,
            "Mais de um cliente com esse nome.",
            codigo: "pedido.cliente_ambiguo");
        problema.GetProperty("detail").GetString().ShouldBe("Informar cliente_id.");
        problema.GetProperty("campo").GetString().ShouldBe("cliente");

        var candidatos = problema.GetProperty("candidatos");
        candidatos.Ids().ShouldBe([primeira.Id(), segunda.Id()]);
        candidatos[0].EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "email", "criado_em"]);
        candidatos[0].GetProperty("email").GetString().ShouldBe("maria@exemplo.com");
        candidatos[0].GetProperty("criado_em").GetString().ShouldBe(primeira.GetProperty("criado_em").GetString());
        candidatos[1].GetProperty("nome").GetString().ShouldBe("maria souza");
        candidatos[1].GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);

        await NadaFoiCriadoAsync(cliente, sessao, clientes: 2, produtos: 0);
    }

    [Fact]
    public async Task Nome_de_produto_com_mais_de_um_cadastro_devolve_422_com_os_candidatos_da_conta_e_nao_cria_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var outraConta = await cliente.AbrirSessaoAsync();
        var primeiro = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 249.9m);
        var segundo = await cliente.CadastrarProdutoAsync(sessao, "CURSO DE EXCEL", 99m);
        await cliente.CadastrarProdutoAsync(outraConta, "Curso de Excel");

        using var resposta = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Cliente novo", produto = "curso de excel", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(
            HttpStatusCode.UnprocessableEntity,
            "Mais de um produto com esse nome.",
            codigo: "pedido.produto_ambiguo");
        problema.GetProperty("detail").GetString().ShouldBe("Informar produto_id.");
        problema.GetProperty("campo").GetString().ShouldBe("produto");

        var candidatos = problema.GetProperty("candidatos");
        candidatos.Ids().ShouldBe([primeiro.Id(), segundo.Id()]);
        candidatos[0].EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "preco", "criado_em"]);
        candidatos[0].GetProperty("preco").GetRawText().ShouldBe("249.90");
        candidatos[1].GetProperty("preco").GetRawText().ShouldBe("99.00");

        // O cliente novo, que o pedido cadastraria, também não fica.
        await NadaFoiCriadoAsync(cliente, sessao, clientes: 0, produtos: 2);
    }

    // Com o nome ambíguo, quem chamou escolhe o id entre os candidatos, e o pedido passa.
    [Fact]
    public async Task Nome_ambiguo_e_resolvido_mandando_o_id_de_um_dos_candidatos()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        var escolhida = await cliente.CadastrarClienteAsync(sessao, "Maria Souza");

        var pedido = await cliente.CriarPedidoAsync(sessao, new { cliente_id = escolhida.Id(), produto = "Curso de Excel", valor = 10m });

        pedido.ClienteId().ShouldBe(escolhida.Id());
    }

    public static TheoryData<string, string, string> CorposInvalidos => new()
    {
        { """{"cliente":"Maria Souza","cliente_id":"0193f6a3-0000-7000-8000-000000000001","produto":"Curso de Excel","valor":10}""", "cliente", "Cliente informado de duas formas. Enviar só cliente ou só cliente_id." },
        { """{"cliente":"Maria Souza","produto":"Curso de Excel","produto_id":"0193f6a3-0000-7000-8000-000000000001","valor":10}""", "produto", "Produto informado de duas formas. Enviar só produto ou só produto_id." },
        { """{"produto":"Curso de Excel","valor":10}""", "cliente", "Cliente não informado. Enviar cliente ou cliente_id." },
        { """{"cliente":"Maria Souza","valor":10}""", "produto", "Produto não informado. Enviar produto ou produto_id." },
        { """{"cliente":"Maria Souza","produto":"Curso de Excel","valor":0}""", "valor", "Valor deve ser maior que zero." },
        { """{"cliente":"Maria Souza","produto":"Curso de Excel","valor":-5}""", "valor", "Valor deve ser maior que zero." },
        { """{"cliente":"Maria Souza","produto":"Curso de Excel","valor":10.555}""", "valor", "Use no máximo duas casas decimais." },
        { """{"cliente":"Maria Souza","produto":"Curso de Excel"}""", "valor", "Campo obrigatório." },
        { """{"cliente":"  ","produto":"Curso de Excel","valor":10}""", "cliente", "Campo obrigatório." },
        { $$"""{"cliente":"Maria Souza","produto":"{{new string('a', 121)}}","valor":10}""", "produto", "Use no máximo 120 caracteres." },
    };

    [Theory]
    [MemberData(nameof(CorposInvalidos))]
    public async Task Corpo_invalido_devolve_400_com_o_erro_no_campo_e_nao_cria_nada(string corpo, string campo, string mensagem)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.EnviarAsync(
            HttpMethod.Post,
            Pedidos,
            sessao.AccessToken,
            new StringContent(corpo, System.Text.Encoding.UTF8, "application/json"),
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, DadosInvalidos);
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe([campo]);
        erros.GetProperty(campo)[0].GetString().ShouldBe(mensagem);

        await NadaFoiCriadoAsync(cliente, sessao, clientes: 0, produtos: 0);
    }

    [Fact]
    public async Task Corpo_sem_cliente_e_sem_produto_reclama_dos_dois()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(Pedidos, sessao.AccessToken, new { valor = 10m }, ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, DadosInvalidos);
        problema.GetProperty("errors").EnumerateObject().Select(erro => erro.Name).ShouldBe(["cliente", "produto"]);
    }

    // O formulário mostra todos os erros de uma vez: a forma de informar cliente e produto é conferida
    // junto com as regras de cada campo, e não só depois que elas passam.
    [Fact]
    public async Task Corpo_vazio_reclama_do_valor_do_cliente_e_do_produto_de_uma_vez()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(Pedidos, sessao.AccessToken, new { }, ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, DadosInvalidos);
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe(["valor", "cliente", "produto"], ignoreOrder: true);
        erros.GetProperty("valor")[0].GetString().ShouldBe("Campo obrigatório.");
        erros.GetProperty("cliente")[0].GetString().ShouldBe("Cliente não informado. Enviar cliente ou cliente_id.");
        erros.GetProperty("produto")[0].GetString().ShouldBe("Produto não informado. Enviar produto ou produto_id.");
    }

    [Fact]
    public async Task Valor_invalido_e_cliente_em_duas_formas_aparecem_juntos()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", cliente_id = Guid.CreateVersion7(), produto = "Curso de Excel", valor = 0m },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, DadosInvalidos);
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(erro => erro.Name).ShouldBe(["valor", "cliente"], ignoreOrder: true);
        erros.GetProperty("cliente")[0].GetString().ShouldBe("Cliente informado de duas formas. Enviar só cliente ou só cliente_id.");
    }

    [Fact]
    public async Task Cliente_ou_produto_por_id_que_nao_existe_devolve_404_e_nao_cria_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var maria = await cliente.CadastrarClienteAsync(sessao);

        using var semCliente = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente_id = Guid.CreateVersion7(), produto = "Curso de Excel", valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());
        using var semProduto = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente_id = maria.Id(), produto_id = Guid.CreateVersion7(), valor = 10m },
            ApiDeCadastrosExtensions.NovaChave());

        await semCliente.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Cliente não encontrado.", codigo: "cliente.nao_encontrado");
        await semProduto.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Produto não encontrado.", codigo: "produto.nao_encontrado");

        await NadaFoiCriadoAsync(cliente, sessao, clientes: 1, produtos: 0);
    }

    [Fact]
    public async Task Excluir_o_cliente_ou_o_produto_que_acabou_de_ganhar_um_pedido_devolve_409()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var pedido = await cliente.CriarPedidoEmTextoAsync(sessao);

        using var exclusaoDoCliente = await cliente.ExcluirAsync($"/customers/{pedido.ClienteId()}", sessao.AccessToken);
        using var exclusaoDoProduto = await cliente.ExcluirAsync($"/products/{pedido.ProdutoId()}", sessao.AccessToken);

        await exclusaoDoCliente.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Cliente com pedidos não pode ser excluído.",
            codigo: "cliente.com_pedidos");
        await exclusaoDoProduto.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Produto com pedidos não pode ser excluído.",
            codigo: "produto.com_pedidos");
    }

    [Fact]
    public async Task Sem_o_header_de_idempotencia_devolve_400_e_nao_cria_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 10m },
            chave: null);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.BadRequest,
            "Header Idempotency-Key obrigatório. Enviar um UUID.",
            codigo: "idempotencia.chave_obrigatoria");
        await NadaFoiCriadoAsync(cliente, sessao, clientes: 0, produtos: 0);
    }

    private static async Task NadaFoiCriadoAsync(HttpClient cliente, SessaoAberta sessao, int clientes, int produtos)
    {
        using var pedidos = await cliente.ObterAsync(Pedidos, sessao.AccessToken);
        using var listaDeClientes = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);
        using var listaDeProdutos = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);

        (await pedidos.LerJsonAsync()).GetArrayLength().ShouldBe(0);
        (await listaDeClientes.LerJsonAsync()).GetArrayLength().ShouldBe(clientes);
        (await listaDeProdutos.LerJsonAsync()).GetArrayLength().ShouldBe(produtos);
    }
}
