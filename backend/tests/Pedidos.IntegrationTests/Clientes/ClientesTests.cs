using System.Net;
using System.Text.Json;
using Microsoft.Net.Http.Headers;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Clientes;

[Collection(ColecaoDeBanco.Nome)]
public sealed class ClientesTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string NaoEncontrado = "Cliente não encontrado.";
    private const string CodigoDeNaoEncontrado = "cliente.nao_encontrado";

    [Fact]
    public async Task Cadastro_devolve_201_com_o_cliente_e_sem_location()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var antes = DateTimeOffset.UtcNow;

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Clientes,
            sessao.AccessToken,
            new { nome = "  Maria Souza ", email = " Maria@Exemplo.com " },
            ApiDeCadastrosExtensions.NovaChave());

        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        resposta.Headers.Contains(HeaderNames.Location).ShouldBeFalse();
        resposta.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();

        var corpo = await resposta.LerJsonAsync();
        corpo.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "email", "criado_em"]);
        corpo.Id().Version.ShouldBe(7);
        corpo.GetProperty("nome").GetString().ShouldBe("Maria Souza");
        corpo.GetProperty("email").GetString().ShouldBe("maria@exemplo.com");
        corpo.GetProperty("criado_em").GetDateTimeOffset().ShouldBe(antes, TimeSpan.FromMinutes(1));
        corpo.GetProperty("criado_em").GetString().ShouldNotBeNull().ShouldEndWith("Z");
    }

    [Fact]
    public async Task Cadastro_grava_o_cliente_na_conta_do_token()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var cadastrado = await cliente.CadastrarClienteAsync(sessao, email: "maria@exemplo.com");

        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var conta = await conexao.UmAsync<Guid>(
            "select conta_id from clientes.clientes where id = @id",
            ("id", cadastrado.Id()));
        conta.ShouldBe(sessao.Conta().Valor);
    }

    [Fact]
    public async Task Cadastro_sem_email_devolve_o_email_nulo()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Clientes,
            sessao.AccessToken,
            new { nome = "Maria Souza" },
            ApiDeCadastrosExtensions.NovaChave());

        resposta.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await resposta.LerJsonAsync()).GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Nome_nao_e_unico_e_a_conta_pode_ter_dois_clientes_com_o_mesmo_nome()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        var primeiro = await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        var segundo = await cliente.CadastrarClienteAsync(sessao, "Maria Souza");

        segundo.Id().ShouldNotBe(primeiro.Id());

        using var lista = await cliente.ObterAsync("/customers?nome=Maria%20Souza", sessao.AccessToken);
        (await lista.LerJsonAsync()).EnumerateArray().Select(item => item.Id())
            .ShouldBe([primeiro.Id(), segundo.Id()]);
    }

    [Fact]
    public async Task Detalhe_devolve_o_mesmo_cliente_do_cadastro()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao, email: "maria@exemplo.com");

        using var resposta = await cliente.ObterAsync($"/customers/{cadastrado.Id()}", sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var corpo = await resposta.LerJsonAsync();
        corpo.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "email", "criado_em"]);
        corpo.Id().ShouldBe(cadastrado.Id());
        corpo.GetProperty("nome").GetString().ShouldBe("Maria Souza");
        corpo.GetProperty("email").GetString().ShouldBe("maria@exemplo.com");

        // A data de quem leu do banco é, letra por letra, a de quem criou: UTC, milissegundos e "Z".
        var criadoEm = corpo.GetProperty("criado_em").GetString().ShouldNotBeNull();
        criadoEm.ShouldMatch(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{3}Z$");
        criadoEm.ShouldBe(cadastrado.GetProperty("criado_em").GetString());
    }

    [Fact]
    public async Task Alteracao_devolve_200_e_troca_o_cadastro_inteiro()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao, email: "maria@exemplo.com");
        var rota = $"/customers/{cadastrado.Id()}";

        // Sem o e-mail no corpo, o cliente fica sem e-mail: a alteração não mistura o novo com o antigo.
        using var resposta = await cliente.AlterarAsync(rota, sessao.AccessToken, new { nome = " Maria S. Lima " });

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var corpo = await resposta.LerJsonAsync();
        corpo.EnumerateObject().Select(campo => campo.Name).ShouldBe(["id", "nome", "email", "criado_em"]);
        corpo.Id().ShouldBe(cadastrado.Id());
        corpo.GetProperty("nome").GetString().ShouldBe("Maria S. Lima");
        corpo.GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        var gravado = await detalhe.LerJsonAsync();
        gravado.GetProperty("nome").GetString().ShouldBe("Maria S. Lima");
        gravado.GetProperty("email").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Exclusao_devolve_204_e_o_cliente_deixa_de_existir()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao);
        var rota = $"/customers/{cadastrado.Id()}";

        using var exclusao = await cliente.ExcluirAsync(rota, sessao.AccessToken);

        exclusao.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await exclusao.Content.ReadAsStringAsync()).ShouldBeEmpty();

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        await detalhe.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);

        using var segundaExclusao = await cliente.ExcluirAsync(rota, sessao.AccessToken);
        await segundaExclusao.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
    }

    [Fact]
    public async Task Cadastro_invalido_devolve_400_com_os_erros_por_campo_e_nao_grava_nada()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Clientes,
            sessao.AccessToken,
            new { nome = new string('a', 121), email = "sem-arroba" },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(["nome", "email"], ignoreOrder: true);
        erros.GetProperty("nome")[0].GetString().ShouldBe("Use no máximo 120 caracteres.");
        erros.GetProperty("email")[0].GetString().ShouldBe("E-mail inválido. Use o formato nome@dominio.com.");

        using var lista = await cliente.ObterAsync(ApiDeCadastrosExtensions.Clientes, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(0);
    }

    [Fact]
    public async Task Cadastro_sem_nenhum_campo_so_reclama_do_nome()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Clientes,
            sessao.AccessToken,
            new { },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(["nome"]);
        erros.GetProperty("nome")[0].GetString().ShouldBe("Campo obrigatório.");
    }

    [Fact]
    public async Task Email_em_branco_e_recusado_e_so_o_campo_ausente_ou_nulo_e_cliente_sem_email()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.CriarAsync(
            ApiDeCadastrosExtensions.Clientes,
            sessao.AccessToken,
            new { nome = "Maria Souza", email = string.Empty },
            ApiDeCadastrosExtensions.NovaChave());

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        problema.GetProperty("errors").EnumerateObject().Select(campo => campo.Name).ShouldBe(["email"]);
    }

    [Fact]
    public async Task Alteracao_invalida_devolve_400_com_os_erros_por_campo_e_nao_muda_o_cliente()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var cadastrado = await cliente.CadastrarClienteAsync(sessao, email: "maria@exemplo.com");
        var rota = $"/customers/{cadastrado.Id()}";

        using var resposta = await cliente.AlterarAsync(rota, sessao.AccessToken, new { nome = " ", email = "a@b" });

        var problema = await resposta.DeveSerProblemaAsync(HttpStatusCode.BadRequest, "Dados inválidos.");
        var erros = problema.GetProperty("errors");
        erros.EnumerateObject().Select(campo => campo.Name).ShouldBe(["nome", "email"], ignoreOrder: true);
        erros.GetProperty("nome")[0].GetString().ShouldBe("Campo obrigatório.");

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        var gravado = await detalhe.LerJsonAsync();
        gravado.GetProperty("nome").GetString().ShouldBe("Maria Souza");
        gravado.GetProperty("email").GetString().ShouldBe("maria@exemplo.com");
    }

    [Fact]
    public async Task Id_que_nao_existe_devolve_404_no_detalhe_na_alteracao_e_na_exclusao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var rota = $"/customers/{Guid.CreateVersion7()}";

        using var detalhe = await cliente.ObterAsync(rota, sessao.AccessToken);
        using var alteracao = await cliente.AlterarAsync(rota, sessao.AccessToken, new { nome = "Maria Souza" });
        using var exclusao = await cliente.ExcluirAsync(rota, sessao.AccessToken);

        await detalhe.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
        await alteracao.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
        await exclusao.DeveSerProblemaAsync(HttpStatusCode.NotFound, NaoEncontrado, CodigoDeNaoEncontrado);
    }

    [Fact]
    public async Task Id_que_nao_e_uuid_devolve_404()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync("/customers/123", sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Recurso não encontrado.");
    }

    public static TheoryData<string, string> Rotas => new()
    {
        { "GET", "/customers" },
        { "POST", "/customers" },
        { "GET", "/customers/0193f6a3-0000-7000-8000-000000000001" },
        { "PUT", "/customers/0193f6a3-0000-7000-8000-000000000001" },
        { "DELETE", "/customers/0193f6a3-0000-7000-8000-000000000001" },
    };

    [Theory]
    [MemberData(nameof(Rotas))]
    public async Task Sem_token_toda_rota_devolve_401(string metodo, string rota)
    {
        using var cliente = fabrica.CreateClient();
        using var corpo = System.Net.Http.Json.JsonContent.Create(new { nome = "Maria Souza" });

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
