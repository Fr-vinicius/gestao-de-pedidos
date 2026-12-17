using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Pedidos.Api.Endpoints.Identidade;
using Pedidos.Api.Middlewares;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Identidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class TratamentoDeErrosTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData(TipoDeErro.Validacao, 400)]
    [InlineData(TipoDeErro.NaoAutorizado, 401)]
    [InlineData(TipoDeErro.NaoEncontrado, 404)]
    [InlineData(TipoDeErro.Conflito, 409)]
    [InlineData(TipoDeErro.RegraDeNegocio, 422)]
    [InlineData(TipoDeErro.Indisponivel, 503)]
    public void Tipo_do_erro_decide_o_status(TipoDeErro tipo, int statusEsperado)
    {
        var problema = new ErroDeDominio(tipo, "teste.motivo", "Mensagem de teste.").ParaProblema();

        problema.StatusCode.ShouldBe(statusEsperado);
        problema.ProblemDetails.Title.ShouldBe("Mensagem de teste.");
        problema.ProblemDetails.Extensions["codigo"].ShouldBe("teste.motivo");
    }

    [Fact]
    public void Todo_tipo_de_erro_tem_status_definido()
    {
        foreach (var tipo in Enum.GetValues<TipoDeErro>())
        {
            ConversorDeErros.StatusDe(tipo).ShouldBeInRange(400, 599);
        }
    }

    [Fact]
    public async Task Rota_que_nao_existe_devolve_404_em_problem_details_para_quem_tem_sessao()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync("/rota-que-nao-existe", sessao.AccessToken);

        await resposta.DeveSerProblemaAsync(HttpStatusCode.NotFound, "Recurso não encontrado.");
    }

    [Fact]
    public async Task Rota_que_nao_existe_devolve_401_para_quem_nao_tem_sessao()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/rota-que-nao-existe");

        await resposta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão ausente ou expirada. Entrar novamente para continuar.");
    }

    [Fact]
    public async Task Falha_de_infraestrutura_devolve_500_em_problem_details_sem_stack_trace()
    {
        // Nada escuta na porta 1: toda ida ao banco falha, como num Postgres fora do ar.
        await using var semBanco = fabrica.WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:App", "Host=127.0.0.1;Port=1;Database=pedidos;Username=pedidos_app;Password=teste;Timeout=3"));
        using var cliente = semBanco.CreateClient();

        using var resposta = await cliente.EntrarAsync(ApiDeIdentidadeExtensions.NovoEmail());

        var problema = await resposta.DeveSerProblemaAsync(
            HttpStatusCode.InternalServerError,
            "Erro inesperado. Tentar novamente em instantes.");
        problema.TryGetProperty("detail", out _).ShouldBeFalse();

        var corpo = problema.GetRawText();
        corpo.ShouldNotContain("Npgsql");
        corpo.ShouldNotContain("Exception");
        corpo.ShouldNotContain("   at ");

        // O que não vai para a resposta fica no log, para quem opera o sistema.
        fabrica.Logs.Linhas.ShouldContain(linha => linha.StartsWith("Error:") && linha.Contains("Npgsql"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("chave-com-menos-de-32-bytes")]
    public void Api_nao_sobe_sem_chave_de_assinatura_de_32_bytes(string chave)
    {
        using var semChave = fabrica.WithWebHostBuilder(builder => builder.UseSetting("Jwt:SigningKey", chave));

        var erro = Should.Throw<OptionsValidationException>(() => semChave.CreateClient());

        erro.Message.ShouldBe("Jwt:SigningKey precisa de no mínimo 32 bytes.");
    }

    [Fact]
    public void Api_nao_sobe_sem_origem_permitida()
    {
        using var semOrigem = fabrica.WithWebHostBuilder(builder => builder.UseSetting("Sessao:OrigensPermitidas:0", string.Empty));

        Should.Throw<OptionsValidationException>(() => semOrigem.CreateClient())
            .Message.ShouldBe("Sessao:OrigensPermitidas precisa de ao menos uma origem.");
    }

    [Fact]
    public async Task Contrato_openapi_e_publico_e_descreve_as_rotas_de_sessao_em_snake_case()
    {
        using var cliente = fabrica.CreateClient();

        using var resposta = await cliente.GetAsync("/openapi/v1.json");

        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        var contrato = await resposta.LerJsonAsync();
        contrato.GetProperty("paths").EnumerateObject().Select(rota => rota.Name).ShouldBe(
            [
                "/auth/register", "/auth/login", "/auth/refresh", "/auth/logout", "/auth/me",
                "/customers", "/customers/{id}", "/products", "/products/{id}",
                "/orders", "/orders/{id}", "/orders/summary", "/orders/stream",
                "/analytics/ask", "/analytics/ask/status",
            ],
            ignoreOrder: true);

        var esquemas = contrato.GetProperty("components").GetProperty("schemas");
        esquemas.GetProperty("RegistrarContaRequest").GetProperty("properties").EnumerateObject()
            .Select(campo => campo.Name)
            .ShouldBe(["nome_da_conta", "nome", "email", "senha"]);
        esquemas.GetProperty("SessaoResponse").GetProperty("properties").EnumerateObject()
            .Select(campo => campo.Name)
            .ShouldBe(["access_token", "expira_em"]);
    }

    [Theory]
    [InlineData("maria@exemplo.com", "m***@exemplo.com")]
    [InlineData("  Maria.Souza@Exemplo.com ", "M***@Exemplo.com")]
    [InlineData("a@b.c", "a***@b.c")]
    [InlineData("sem-arroba", "***")]
    [InlineData("@exemplo.com", "***")]
    [InlineData("maria@", "***")]
    [InlineData("", "***")]
    [InlineData(null, "***")]
    public void Email_vai_para_o_log_so_com_a_primeira_letra_e_o_dominio(string? email, string esperado)
    {
        MascaraDeEmail.Aplicar(email).ShouldBe(esperado);
    }
}
