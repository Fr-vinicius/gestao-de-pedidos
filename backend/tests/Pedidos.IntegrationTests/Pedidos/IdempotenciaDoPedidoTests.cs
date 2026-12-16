using System.Net;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Pedidos;

/// <summary>Obrigatórios 7 e 8: a Idempotency-Key no POST /orders, o reenvio do formulário e a chave reaproveitada.</summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class IdempotenciaDoPedidoTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private const string Pedidos = ApiDePedidosExtensions.Pedidos;

    private static readonly object Pedido = new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 249.90m };

    [Fact]
    public async Task Mesma_chave_com_o_mesmo_corpo_nao_cria_outro_pedido_e_devolve_a_mesma_resposta_e_o_mesmo_location()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();

        using var primeira = await cliente.CriarAsync(Pedidos, sessao.AccessToken, Pedido, chave);
        using var repetida = await cliente.CriarAsync(Pedidos, sessao.AccessToken, Pedido, chave);

        primeira.StatusCode.ShouldBe(HttpStatusCode.Created);
        repetida.StatusCode.ShouldBe(HttpStatusCode.Created);
        repetida.Header(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBe("true");
        repetida.Headers.Location.ShouldNotBeNull().ShouldBe(primeira.Headers.Location);
        repetida.Content.Headers.ContentType?.ToString().ShouldBe(primeira.Content.Headers.ContentType?.ToString());
        (await repetida.Content.ReadAsStringAsync()).ShouldBe(await primeira.Content.ReadAsStringAsync());

        using var lista = await cliente.ObterAsync(Pedidos, sessao.AccessToken);
        (await lista.LerJsonAsync()).GetArrayLength().ShouldBe(1);

        // Nem o pedido, nem os cadastros, nem a mensagem do outbox saem em dobro.
        await using var conexao = await banco.AbrirConexaoAsync(banco.ConexaoDoSuperusuario);
        var linhas = await conexao.UmAsync<string>(
            """
            select (select count(*) from pedidos.pedidos where conta_id = @conta)
                || '|' || (select count(*) from clientes.clientes where conta_id = @conta)
                || '|' || (select count(*) from catalogo.produtos where conta_id = @conta)
                || '|' || (select count(*) from plataforma.outbox_mensagens where conta_id = @conta)
            """,
            ("conta", sessao.Conta().Valor));
        linhas.ShouldBe("1|1|1|1");
    }

    [Fact]
    public async Task Mesma_chave_com_corpo_diferente_devolve_422_e_nao_cria_outro_pedido()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var chave = ApiDeCadastrosExtensions.NovaChave();
        using var primeira = await cliente.CriarAsync(Pedidos, sessao.AccessToken, Pedido, chave);

        using var comOutroCorpo = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "Maria Souza", produto = "Curso de Excel", valor = 300m },
            chave);

        await comOutroCorpo.DeveSerProblemaAsync(
            HttpStatusCode.UnprocessableEntity,
            "Idempotency-Key já usada em outra requisição. Gerar uma chave nova.",
            codigo: "idempotencia.chave_reutilizada");
        comOutroCorpo.Headers.Location.ShouldBeNull();

        using var lista = await cliente.ObterAsync(Pedidos, sessao.AccessToken);
        var pedidos = await lista.LerJsonAsync();
        pedidos.GetArrayLength().ShouldBe(1);
        pedidos[0].GetProperty("valor").GetRawText().ShouldBe("249.90");
    }

    [Fact]
    public async Task Pedido_recusado_nao_prende_a_chave_e_a_correcao_segue_com_a_mesma()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        await cliente.CadastrarClienteAsync(sessao, "Maria Souza");
        var chave = ApiDeCadastrosExtensions.NovaChave();

        using var ambiguo = await cliente.CriarAsync(Pedidos, sessao.AccessToken, Pedido, chave);
        using var corrigido = await cliente.CriarAsync(
            Pedidos,
            sessao.AccessToken,
            new { cliente = "João Lima", produto = "Curso de Excel", valor = 249.90m },
            chave);

        ambiguo.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        corrigido.StatusCode.ShouldBe(HttpStatusCode.Created);
        corrigido.Headers.Contains(ApiDeCadastrosExtensions.HeaderDeRepeticao).ShouldBeFalse();
    }
}
