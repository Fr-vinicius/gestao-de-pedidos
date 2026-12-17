using System.Net;
using System.Text.Json;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests;

/// <summary>O frontend gera os tipos a partir deste contrato: os nomes e os tipos daqui são os do JSON.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ContratoDosCadastrosTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Theory]
    [InlineData("/customers", "CadastrarClienteRequest", "AlterarClienteRequest", "ClienteResponse", "email")]
    [InlineData("/products", "CadastrarProdutoRequest", "AlterarProdutoRequest", "ProdutoResponse", "preco")]
    public async Task Contrato_descreve_os_cadastros_em_snake_case(
        string rota,
        string cadastro,
        string alteracao,
        string resposta,
        string segundoCampo)
    {
        var contrato = await LerContratoAsync();
        var esquemas = contrato.GetProperty("components").GetProperty("schemas");

        CamposDe(esquemas, cadastro).ShouldBe(["nome", segundoCampo]);
        CamposDe(esquemas, alteracao).ShouldBe(["nome", segundoCampo]);
        CamposDe(esquemas, resposta).ShouldBe(["id", "nome", segundoCampo, "criado_em"]);

        var caminhos = contrato.GetProperty("paths");
        caminhos.GetProperty(rota).EnumerateObject().Select(metodo => metodo.Name)
            .ShouldBe(["get", "post"], ignoreOrder: true);
        caminhos.GetProperty($"{rota}/{{id}}").EnumerateObject().Select(metodo => metodo.Name)
            .ShouldBe(["get", "put", "delete"], ignoreOrder: true);

        caminhos.GetProperty(rota).GetProperty("get").GetProperty("parameters").EnumerateArray()
            .Select(parametro => parametro.GetProperty("name").GetString())
            .ShouldBe(["busca", "nome", "ordem", "pagina", "tamanho"]);

        // O header não é parâmetro do handler: sem a declaração, o cliente gerado não saberia dele.
        var chave = caminhos.GetProperty(rota).GetProperty("post").GetProperty("parameters").EnumerateArray()
            .ShouldHaveSingleItem();
        chave.GetProperty("name").GetString().ShouldBe("Idempotency-Key");
        chave.GetProperty("in").GetString().ShouldBe("header");
        chave.GetProperty("required").GetBoolean().ShouldBeTrue();
        chave.GetProperty("schema").GetProperty("format").GetString().ShouldBe("uuid");
    }

    [Fact]
    public async Task Preco_e_numero_no_contrato()
    {
        var contrato = await LerContratoAsync();

        var preco = contrato.GetProperty("components").GetProperty("schemas")
            .GetProperty("ProdutoResponse").GetProperty("properties").GetProperty("preco");

        preco.GetRawText().ShouldContain("number");
    }

    [Fact]
    public async Task Email_do_cliente_e_opcional_no_contrato()
    {
        var contrato = await LerContratoAsync();
        var esquemas = contrato.GetProperty("components").GetProperty("schemas");

        foreach (var requisicao in new[] { "CadastrarClienteRequest", "AlterarClienteRequest" })
        {
            esquemas.GetProperty(requisicao).GetProperty("required").EnumerateArray()
                .Select(campo => campo.GetString())
                .ShouldBe(["nome"]);
        }
    }

    private async Task<JsonElement> LerContratoAsync()
    {
        using var cliente = fabrica.CreateClient();
        using var resposta = await cliente.GetAsync("/openapi/v1.json");
        resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        return await resposta.LerJsonAsync();
    }

    private static IEnumerable<string> CamposDe(JsonElement esquemas, string tipo) =>
        esquemas.GetProperty(tipo).GetProperty("properties").EnumerateObject().Select(campo => campo.Name);
}
