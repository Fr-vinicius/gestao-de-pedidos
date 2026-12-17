using System.Net;
using System.Text;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Idempotencia;

/// <summary>A Idempotency-Key dos POSTs que criam, exercitada em /customers e /products.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IdempotenciaTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Clientes = ApiDeCadastrosExtensions.Clientes;
    private const string Produtos = ApiDeCadastrosExtensions.Produtos;

    private static readonly object Maria = new { nome = "Maria Souza", email = "maria@exemplo.com" };

    [Fact]
    public async Task Mesma_chave_com_o_mesmo_corpo_devolve_a_resposta_guardada_e_nao_cria_outro_cliente()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();

        using var primeira = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);
        using var repetida = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);

        primeira.StatusCode.ShouldBe(HttpStatusCode.Created);
        primeira.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        repetida.StatusCode.ShouldBe(HttpStatusCode.Created);
        repetida.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");
        repetida.Content.Headers.ContentType?.ToString().ShouldBe(primeira.Content.Headers.ContentType?.ToString());
        (await repetida.Content.ReadAsStringAsync()).ShouldBe(await primeira.Content.ReadAsStringAsync());
        repetida.Headers.Location.ShouldNotBeNull().ShouldBe(primeira.Headers.Location);

        using var lista = await cliente.ObterAsync(Clientes, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Resposta_repetida_e_a_que_foi_guardada_mesmo_que_o_cadastro_tenha_mudado_depois()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        using var primeira = await cliente.CriarAsync(Produtos, sessao.AccessToken, new { nome = "Curso de Excel", preco = 10.5m }, chave);
        var corpoDaPrimeira = await primeira.Content.ReadAsStringAsync();
        var id = (await primeira.LerJsonAsync()).Id();
        using var alteracao = await cliente.AlterarAsync($"/products/{id}", sessao.AccessToken, new { nome = "Outro nome", preco = 99m });

        using var repetida = await cliente.CriarAsync(Produtos, sessao.AccessToken, new { nome = "Curso de Excel", preco = 10.5m }, chave);

        repetida.StatusCode.ShouldBe(HttpStatusCode.Created);
        repetida.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");
        var corpoDaRepetida = await repetida.Content.ReadAsStringAsync();
        corpoDaRepetida.ShouldBe(corpoDaPrimeira);
        corpoDaRepetida.ShouldContain("\"preco\":10.50,");
    }

    [Fact]
    public async Task Espaco_em_branco_e_ordem_dos_campos_nao_fazem_o_mesmo_conteudo_parecer_outro()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        using var compacto = Json("""{"nome":"Maria Souza","email":"maria@exemplo.com"}""");
        using var espacado = Json(
            """
            {
                "email" : "maria@exemplo.com",
                "nome"  : "Maria Souza"
            }
            """);

        using var primeira = await cliente.EnviarAsync(HttpMethod.Post, Clientes, sessao.AccessToken, compacto, chave);
        using var repetida = await cliente.EnviarAsync(HttpMethod.Post, Clientes, sessao.AccessToken, espacado, chave);

        primeira.StatusCode.ShouldBe(HttpStatusCode.Created);
        repetida.StatusCode.ShouldBe(HttpStatusCode.Created);
        repetida.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");
        (await repetida.LerJsonAsync()).Id().ShouldBe((await primeira.LerJsonAsync()).Id());
    }

    [Fact]
    public async Task Mesma_chave_com_corpo_diferente_devolve_422_e_nao_cria_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        using var primeira = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);

        using var comOutroCorpo = await cliente.CriarAsync(
            Clientes,
            sessao.AccessToken,
            new { nome = "João Lima", email = "maria@exemplo.com" },
            chave);

        var problema = await comOutroCorpo.DeveSerProblemaAsync(
            HttpStatusCode.UnprocessableEntity,
            "Idempotency-Key já usada em outra requisição. Gerar uma chave nova.",
            codigo: "idempotencia.chave_reutilizada");
        problema.GetProperty("type").GetString().ShouldBe("https://tools.ietf.org/html/rfc9110#section-15.5.21");
        comOutroCorpo.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        using var lista = await cliente.ObterAsync(Clientes, sessao.AccessToken);
        (await lista.LerJsonAsync()).Nomes().ShouldBe(["Maria Souza"]);
    }

    [Fact]
    public async Task Mesma_chave_em_outra_rota_devolve_422_e_nao_cria_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        using var cadastroDeCliente = await cliente.CriarAsync(Clientes, sessao.AccessToken, new { nome = "Curso de Excel" }, chave);

        using var emOutraRota = await cliente.CriarAsync(
            Produtos,
            sessao.AccessToken,
            new { nome = "Curso de Excel", preco = 10 },
            chave);

        cadastroDeCliente.StatusCode.ShouldBe(HttpStatusCode.Created);
        await emOutraRota.DeveSerProblemaAsync(
            HttpStatusCode.UnprocessableEntity,
            "Idempotency-Key já usada em outra requisição. Gerar uma chave nova.",
            codigo: "idempotencia.chave_reutilizada");

        using var produtos = await cliente.ObterAsync(Produtos, sessao.AccessToken);
        (await produtos.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Theory]
    [InlineData(Clientes)]
    [InlineData(Produtos)]
    public async Task Sem_o_header_devolve_400_e_nao_cria_nada(string rota)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            rota,
            sessao.AccessToken,
            new { nome = "Curso de Excel", preco = 10 },
            chave: null);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.BadRequest,
            "Header Idempotency-Key obrigatório. Enviar um UUID.",
            codigo: "idempotencia.chave_obrigatoria");

        using var lista = await cliente.ObterAsync(rota, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Theory]
    [InlineData("chave-que-nao-e-uuid")]
    [InlineData("12345")]
    [InlineData("0193f6a2-7c1e-7b3a-9c51")]
    public async Task Header_que_nao_e_uuid_devolve_400_e_nao_cria_nada(string chave)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.BadRequest,
            "Idempotency-Key inválida. Enviar um UUID.",
            codigo: "idempotencia.chave_invalida");

        using var lista = await cliente.ObterAsync(Clientes, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Mesma_chave_em_duas_contas_nao_se_enxerga()
    {
        using var cliente = fabrica.CreateClient();
        var contaA = await cliente.AbrirSessaoAsync();
        var contaB = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();

        using var daContaA = await cliente.CriarAsync(Clientes, contaA.AccessToken, new { nome = "Cliente da conta A" }, chave);
        using var daContaB = await cliente.CriarAsync(Clientes, contaB.AccessToken, new { nome = "Cliente da conta B" }, chave);
        using var repetidaDaB = await cliente.CriarAsync(Clientes, contaB.AccessToken, new { nome = "Cliente da conta B" }, chave);

        daContaA.StatusCode.ShouldBe(HttpStatusCode.Created);

        // Para a conta B a chave é nova: nem 422 pelo corpo diferente, nem a resposta da conta A.
        daContaB.StatusCode.ShouldBe(HttpStatusCode.Created);
        daContaB.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();
        (await daContaB.LerJsonAsync()).GetProperty("nome").GetString().ShouldBe("Cliente da conta B");

        repetidaDaB.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");
        (await repetidaDaB.Content.ReadAsStringAsync()).ShouldNotContain("Cliente da conta A");

        using var listaDaA = await cliente.ObterAsync(Clientes, contaA.AccessToken);
        using var listaDaB = await cliente.ObterAsync(Clientes, contaB.AccessToken);
        (await listaDaA.LerJsonAsync()).Nomes().ShouldBe(["Cliente da conta A"]);
        (await listaDaB.LerJsonAsync()).Nomes().ShouldBe(["Cliente da conta B"]);
    }

    [Fact]
    public async Task Requisicao_recusada_nao_prende_a_chave_e_a_correcao_segue_com_a_mesma()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();

        using var invalida = await cliente.CriarAsync(Produtos, sessao.AccessToken, new { nome = "Curso de Excel", preco = 0 }, chave);
        using var corrigida = await cliente.CriarAsync(Produtos, sessao.AccessToken, new { nome = "Curso de Excel", preco = 10 }, chave);

        invalida.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        corrigida.StatusCode.ShouldBe(HttpStatusCode.Created);
        corrigida.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        (await ChavesGravadasAsync(sessao, chave)).ShouldBe(1);
    }

    [Fact]
    public async Task Chave_guarda_a_rota_o_hash_do_corpo_o_status_a_resposta_e_a_validade_de_24_horas()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();

        using var resposta = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);
        var corpo = await resposta.Content.ReadAsStringAsync();
        var location = resposta.Headers.Location.ShouldNotBeNull().OriginalString;

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var gravada = await conexao.UmAsync<string>(
            """
            select rota || '|' || length(hash_requisicao) || '|' || situacao || '|' || status_http || '|'
                || extract(epoch from expira_em - criada_em)::int || '|' || resposta
            from plataforma.chaves_idempotencia
            where conta_id = @conta and chave = @chave
            """,
            ("conta", sessao.Conta().Valor),
            ("chave", Guid.Parse(chave)));

        // A coluna guarda o Location ao lado do corpo, e o corpo entra como foi enviado, letra por letra.
        gravada.ShouldBe($$"""POST /customers|64|Concluida|201|86400|{"location":"{{location}}","corpo":{{corpo}}}""");
    }

    // Uma requisição com a chave ainda não terminou: aqui, quem segura a trava dela é o próprio teste.
    [Fact]
    public async Task Chave_de_requisicao_em_andamento_devolve_409_e_fica_livre_quando_ela_termina()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = Guid.NewGuid();
        var trava = $"idempotencia:{sessao.Conta().Valor:N}:{chave:N}";

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDaAplicacao, sessao.Conta());
        await using (var emAndamento = await conexao.BeginTransactionAsync())
        {
            await conexao.ExecutarAsync("select pg_advisory_xact_lock(hashtextextended(@chave, 0))", ("chave", trava));

            using var paralela = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave.ToString());

            await paralela.DeveSerProblemaAsync(
                HttpStatusCode.Conflict,
                "Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente.",
                codigo: "idempotencia.em_andamento");

            // A outra requisição caiu sem confirmar nada: o banco desfaz a transação e solta a trava.
            await emAndamento.RollbackAsync();
        }

        using var depois = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave.ToString());

        depois.StatusCode.ShouldBe(HttpStatusCode.Created);
        depois.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        using var lista = await cliente.ObterAsync(Clientes, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Chave_sem_resposta_guardada_devolve_409()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        using var primeira = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        await conexao.ExecutarAsync(
            """
            update plataforma.chaves_idempotencia
            set situacao = 'EmAndamento', status_http = null, resposta = null
            where conta_id = @conta and chave = @chave
            """,
            ("conta", sessao.Conta().Valor),
            ("chave", Guid.Parse(chave)));

        using var repetida = await cliente.CriarAsync(Clientes, sessao.AccessToken, Maria, chave);

        await repetida.DeveSerProblemaAsync(
            HttpStatusCode.Conflict,
            "Requisição com esta Idempotency-Key ainda em andamento. Aguardar e tentar novamente.",
            codigo: "idempotencia.em_andamento");
    }

    private async Task<long> ChavesGravadasAsync(SessaoAberta sessao, string chave)
    {
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);

        return await conexao.UmAsync<long>(
            "select count(*) from plataforma.chaves_idempotencia where conta_id = @conta and chave = @chave",
            ("conta", sessao.Conta().Valor),
            ("chave", Guid.Parse(chave)));
    }

    private static StringContent Json(string corpo) => new(corpo, Encoding.UTF8, "application/json");
}
