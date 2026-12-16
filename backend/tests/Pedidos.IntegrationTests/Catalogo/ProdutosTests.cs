using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.Net.Http.Headers;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Catalogo;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ProdutosTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string NaoEncontrado = "Produto não encontrado.";
    private const string CodigoDeNaoEncontrado = "produto.nao_encontrado";

    [Fact]
    public async Task Cadastro_devolve_201_com_o_produto_e_sem_location()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var antes = DateTimeOffset.UtcNow;

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Produtos,
            sessao.AccessToken,
            new { nome = "  Curso de Excel ", preco = 249.90m },
            ApiDeCadastrosExtensions.NovaChave());

        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        resposta.Headers.Contains(HeaderNames.Location).ShouldBeFalse();
        resposta.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        var corpo = await resposta.LerJsonAsync();
        corpo.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "preco", "criado_em"]);
        corpo.Id().Version.ShouldBe(7);
        corpo.GetProperty("nome").GetString().ShouldBe("Curso de Excel");
        corpo.GetProperty("preco").GetDecimal().ShouldBe(249.90m);
        corpo.GetProperty("criado_em").GetDateTimeOffset().ShouldBe(antes, TimeSpan.FromMinutes(1));
        corpo.GetProperty("criado_em").GetString().ShouldNotBeNull().ShouldEndWith("Z");
    }

    [Fact]
    public async Task Cadastro_grava_o_produto_na_conta_do_token()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var cadastrado = await cliente.CadastrarProdutoAsync(sessao);

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var conta = await conexao.UmAsync<Guid>(
            "select conta_id from catalogo.produtos where id = @id",
            ("id", cadastrado.Id()));
        conta.ShouldBe(sessao.Conta().Valor);
    }

    // O número chega como foi digitado (10.5, 10, 10.50) e sai sempre com duas casas, na resposta do
    // cadastro, que vem do agregado recém-criado, e nas leituras, que vêm do banco.
    [Theory]
    [InlineData("10.5", "10.50")]
    [InlineData("10", "10.00")]
    [InlineData("10.50", "10.50")]
    [InlineData("0.1", "0.10")]
    [InlineData("9999999999.99", "9999999999.99")]
    public async Task Preco_sai_sempre_com_duas_casas_no_json(string enviado, string esperado)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        using var corpo = new StringContent(
            $$"""{ "nome": "Curso de Excel", "preco": {{enviado}} }""",
            Encoding.UTF8,
            "application/json");

        using var cadastro = await cliente.EnviarAsync(
            HttpMethod.Post,
            ApiDeCadastrosExtensions.Produtos,
            sessao.AccessToken,
            corpo,
            ApiDeCadastrosExtensions.NovaChave());
        cadastro.StatusCode.ShouldBe(HttpStatusCode.Created);
        var id = (await cadastro.LerJsonAsync()).Id();

        using var detalhe = await cliente.ObterAsync($"/products/{id}", sessao.AccessToken);
        using var lista = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);
        using var alteracao = await cliente.EnviarAsync(
            HttpMethod.Put,
            $"/products/{id}",
            sessao.AccessToken,
            new StringContent($$"""{ "nome": "Curso de Excel", "preco": {{enviado}} }""", Encoding.UTF8, "application/json"));

        var precoNoJson = $"\"preco\":{esperado},";
        (await cadastro.Content.ReadAsStringAsync()).ShouldContain(precoNoJson);
        (await detalhe.Content.ReadAsStringAsync()).ShouldContain(precoNoJson);
        (await lista.Content.ReadAsStringAsync()).ShouldContain(precoNoJson);
        (await alteracao.Content.ReadAsStringAsync()).ShouldContain(precoNoJson);
    }

    [Fact]
    public async Task Nome_nao_e_unico_e_a_conta_pode_ter_dois_produtos_com_o_mesmo_nome()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var primeiro = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 100m);
        var segundo = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 200m);

        segundo.Id().ShouldNotBe(primeiro.Id());

        using var lista = await cliente.ObterAsync("/products?nome=curso%20de%20excel", sessao.AccessToken);
        (await lista.LerJsonAsync()).EnumerateArray().Select(item => item.Id())
            .ShouldBe([primeiro.Id(), segundo.Id()]);
    }

    [Fact]
    public async Task Detalhe_devolve_o_mesmo_produto_do_cadastro()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 249.90m);

        using var resposta = await cliente.ObterAsync($"/products/{cadastrado.Id()}", sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var corpo = await resposta.LerJsonAsync();
        corpo.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "preco", "criado_em"]);
        corpo.Id().ShouldBe(cadastrado.Id());
        corpo.GetProperty("nome").GetString().ShouldBe("Curso de Excel");
        corpo.GetProperty("preco").GetDecimal().ShouldBe(249.90m);
        corpo.GetProperty("criado_em").GetString().ShouldNotBeNull().ShouldEndWith("Z");
    }

    [Fact]
    public async Task Alteracao_devolve_200_com_o_produto_alterado()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 249.90m);
        var rota = $"/products/{cadastrado.Id()}";

        using var resposta = await cliente.AlterarAsync(
            rota,
            sessao.AccessToken,
            new { nome = " Curso de Excel Avançado ", preco = 399m });

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var corpo = await resposta.LerJsonAsync();
        corpo.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "preco", "criado_em"]);
        corpo.Id().ShouldBe(cadastrado.Id());
        corpo.GetProperty("nome").GetString().ShouldBe("Curso de Excel Avançado");
        corpo.GetProperty("preco").GetDecimal().ShouldBe(399m);

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        var gravado = await detalhe.LerJsonAsync();
        gravado.GetProperty("nome").GetString().ShouldBe("Curso de Excel Avançado");
        gravado.GetProperty("preco").GetDecimal().ShouldBe(399m);
    }

    [Fact]
    public async Task Exclusao_devolve_204_e_o_produto_deixa_de_existir()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao);
        var rota = $"/products/{cadastrado.Id()}";

        using var exclusao = await cliente.ExcluirAsync(rota, sessao.AccessToken);

        exclusao.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await exclusao.Content.ReadAsStringAsync()).ShouldBeEmpty();

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        await detalhe.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);

        using var segundaExclusao = await cliente.ExcluirAsync(rota, sessao.AccessToken);
        await segundaExclusao.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
    }

    [Theory]
    [InlineData("0", "Valor deve ser maior que zero.")]
    [InlineData("-1", "Valor deve ser maior que zero.")]
    [InlineData("10.555", "Use no máximo duas casas decimais.")]
    [InlineData("10000000000", "Valor acima do limite de R$ 9.999.999.999,99.")]
    [InlineData("null", "Campo obrigatório.")]
    public async Task Preco_invalido_devolve_400_com_a_mensagem_do_dominio_e_nao_grava_nada(string preco, string mensagem)
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        using var corpo = new StringContent(
            $$"""{ "nome": "Curso de Excel", "preco": {{preco}} }""",
            Encoding.UTF8,
            "application/json");

        using var resposta = await cliente.EnviarAsync(
            HttpMethod.Post,
            ApiDeCadastrosExtensions.Produtos,
            sessao.AccessToken,
            corpo,
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(["preco"]);
        erros.GetProperty("preco")[0].GetString().ShouldBe(mensagem);

        using var lista = await cliente.ObterAsync(ApiDeCadastrosExtensions.Produtos, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Cadastro_sem_nenhum_campo_devolve_400_com_os_dois_campos()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Produtos,
            sessao.AccessToken,
            new { },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(["nome", "preco"], ignoreOrder: true);
        erros.GetProperty("nome")[0].GetString().ShouldBe("Campo obrigatório.");
        erros.GetProperty("preco")[0].GetString().ShouldBe("Campo obrigatório.");
    }

    [Fact]
    public async Task Preco_que_nao_e_numero_devolve_400()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Produtos,
            sessao.AccessToken,
            new { nome = "Curso de Excel", preco = "dez reais" },
            ApiDeCadastrosExtensions.NovaChave());

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.BadRequest,
            "Requisição inválida. Conferir o formato do corpo enviado.");
    }

    [Fact]
    public async Task Alteracao_invalida_devolve_400_com_os_erros_por_campo_e_nao_muda_o_produto()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarProdutoAsync(sessao, "Curso de Excel", 249.90m);
        var rota = $"/products/{cadastrado.Id()}";

        using var resposta = await cliente.AlterarAsync(rota, sessao.AccessToken, new { nome = new string('a', 121), preco = 0 });

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(["nome", "preco"], ignoreOrder: true);
        erros.GetProperty("nome")[0].GetString().ShouldBe("Use no máximo 120 caracteres.");
        erros.GetProperty("preco")[0].GetString().ShouldBe("Valor deve ser maior que zero.");

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        var gravado = await detalhe.LerJsonAsync();
        gravado.GetProperty("nome").GetString().ShouldBe("Curso de Excel");
        gravado.GetProperty("preco").GetDecimal().ShouldBe(249.90m);
    }

    [Fact]
    public async Task Id_que_nao_existe_devolve_404_no_detalhe_na_alteracao_e_na_exclusao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var rota = $"/products/{Guid.CreateVersion7()}";

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        using var alteracao = await cliente.AlterarAsync(rota, sessao.AccessToken, new { nome = "Curso de Excel", preco = 10 });
        using var exclusao = await cliente.ExcluirAsync(rota, sessao.AccessToken);

        await detalhe.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
        await alteracao.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
        await exclusao.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
    }

    public static TheoryData<string, string> Rotas => new()
    {
        { "GET", "/products" },
        { "POST", "/products" },
        { "GET", "/products/0193f6a4-0000-7000-8000-000000000001" },
        { "PUT", "/products/0193f6a4-0000-7000-8000-000000000001" },
        { "DELETE", "/products/0193f6a4-0000-7000-8000-000000000001" },
    };

    [Theory]
    [MemberData(nameof(Rotas))]
    public async Task Sem_token_toda_rota_devolve_401(string metodo, string rota)
    {
        using var cliente = fabrica.CreateClient();
        using var corpo = JsonContent.Create(new { nome = "Curso de Excel", preco = 10 });

        using var resposta = await cliente.EnviarAsync(
            new HttpMethod(metodo),
            rota,
            accessToken: null,
            metodo is "POST" or "PUT" ? corpo : null,
            metodo is "POST" ? ApiDeCadastrosExtensions.NovaChave() : null);

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão ausente ou expirada. Entrar novamente para continuar.");
    }
}
