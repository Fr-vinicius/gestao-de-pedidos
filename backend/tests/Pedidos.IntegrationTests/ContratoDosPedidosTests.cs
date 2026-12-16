using System.Net;
using System.Text.Json;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests;

/// <summary>O frontend gera os tipos a partir deste contrato: os nomes e os tipos daqui são os do JSON.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class ContratoDosPedidosTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Contrato_descreve_as_rotas_de_pedido()
    {
        var caminhos = (await LerContratoAsync()).GetProperty("paths");

        caminhos.GetProperty("/orders").EnumerateObject().Select(metodo => metodo.Name).ShouldBe(["get", "post"], ignoreOrder: true);
        caminhos.GetProperty("/orders/{id}").EnumerateObject().Select(metodo => metodo.Name).ShouldBe(["get"]);
        caminhos.GetProperty("/orders/summary").EnumerateObject().Select(metodo => metodo.Name).ShouldBe(["get"]);

        caminhos.GetProperty("/orders").GetProperty("get").GetProperty("parameters").EnumerateArray()
            .Select(parametro => parametro.GetProperty("name").GetString())
            .ShouldBe(["status", "busca", "ordem", "pagina", "tamanho"]);
    }

    [Fact]
    public async Task Post_de_pedido_exige_a_idempotency_key_no_contrato()
    {
        var caminhos = (await LerContratoAsync()).GetProperty("paths");

        var chave = caminhos.GetProperty("/orders").GetProperty("post").GetProperty("parameters").EnumerateArray()
            .ShouldHaveSingleItem();
        chave.GetProperty("name").GetString().ShouldBe("Idempotency-Key");
        chave.GetProperty("in").GetString().ShouldBe("header");
        chave.GetProperty("required").GetBoolean().ShouldBeTrue();
        chave.GetProperty("schema").GetProperty("format").GetString().ShouldBe("uuid");
    }

    [Fact]
    public async Task Contrato_descreve_o_pedido_em_snake_case()
    {
        var esquemas = (await LerContratoAsync()).GetProperty("components").GetProperty("schemas");
        string[] pedido = ["id", "cliente", "produto", "cliente_id", "produto_id", "valor", "status", "data_criacao"];

        CamposDe(esquemas, "CriarPedidoRequest").ShouldBe(["valor", "cliente", "cliente_id", "produto", "produto_id"]);
        esquemas.GetProperty("CriarPedidoRequest").GetProperty("required").EnumerateArray()
            .Select(campo => campo.GetString())
            .ShouldBe(["valor"]);
        CamposDe(esquemas, "PedidoResponse").ShouldBe(pedido);
        CamposDe(esquemas, "PedidoDetalhadoResponse").ShouldBe([.. pedido, "historico"]);
        CamposDe(esquemas, "AlteracaoDeStatusResponse").ShouldBe(["status_anterior", "status_novo", "ocorrido_em"]);
        CamposDe(esquemas, "ResumoDePedidosResponse").ShouldBe(["pendente", "processando", "finalizado"]);

        esquemas.GetProperty("PedidoResponse").GetProperty("properties").GetProperty("valor").GetRawText().ShouldContain("number");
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
