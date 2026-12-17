using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using Pedidos.Application.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.Observabilidade;

[Collection(ColecaoDeBanco.Nome)]
public sealed class TelemetriaDaApiTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    // A fonte dos spans das requisições, criada pelo próprio ASP.NET Core.
    private const string FonteDoAspNetCore = "Microsoft.AspNetCore";

    private const string FonteDoNpgsql = "Npgsql";

    // Porta onde ninguém escuta: toda exportação falha.
    private const string ColetorForaDoAr = "http://127.0.0.1:1";

    [Fact]
    public async Task Trace_id_do_erro_e_o_trace_da_requisicao_com_a_conta_da_sessao()
    {
        using var spans = new SpansCapturados(FonteDoAspNetCore);
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        using var resposta = await cliente.ObterAsync($"{ApiDePedidosExtensions.Pedidos}/{Guid.CreateVersion7()}", sessao.AccessToken);

        resposta.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var traceId = ActivityTraceId.CreateFromString((await resposta.LerJsonAsync()).GetProperty("trace_id").GetString().ShouldNotBeNull());
        await Esperar.AteAsync("o span da requisição terminado", () => spans.DoTrace(traceId).Count > 0);
        var requisicao = spans.DoTrace(traceId).ShouldHaveSingleItem();
        requisicao.Kind.ShouldBe(ActivityKind.Server);
        Guid.TryParse(requisicao.GetTagItem(Rastreamento.ContaId) as string, out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Span_do_banco_leva_o_banco_e_o_servidor_sem_o_usuario()
    {
        using var spans = new SpansCapturados(FonteDoNpgsql);
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();
        var usuario = new NpgsqlConnectionStringBuilder(banco.ConexaoDaAplicacao).Username.ShouldNotBeNull();

        using var resposta = await cliente.ObterAsync($"{ApiDePedidosExtensions.Pedidos}/{Guid.CreateVersion7()}", sessao.AccessToken);

        var traceId = ActivityTraceId.CreateFromString((await resposta.LerJsonAsync()).GetProperty("trace_id").GetString().ShouldNotBeNull());
        await Esperar.AteAsync("o span do banco terminado", () => spans.DoTrace(traceId).Count > 0);
        var comando = spans.DoTrace(traceId)[0];
        comando.GetTagItem("db.namespace").ShouldNotBeNull();
        comando.GetTagItem("server.address").ShouldNotBeNull();
        comando.TagObjects.Select(tag => $"{tag.Key}={tag.Value}").ShouldNotContain(tag => tag.Contains(usuario));
    }

    [Fact]
    public async Task Com_o_coletor_fora_do_ar_a_API_cria_o_pedido_e_para_sem_erro()
    {
        // No fim do teste, parar a API descarrega o que ficou no lote: a exportação falha, e a parada termina sem exceção.
        await using var api = fabrica.WithWebHostBuilder(construtor => construtor.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", ColetorForaDoAr));
        using var cliente = api.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        (await cliente.CriarPedidoEmTextoAsync(sessao)).Id().ShouldNotBe(Guid.Empty);
    }
}
