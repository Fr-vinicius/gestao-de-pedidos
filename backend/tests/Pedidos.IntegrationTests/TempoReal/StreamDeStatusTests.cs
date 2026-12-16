using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Pedidos.Api.TempoReal;
using Pedidos.Domain.Comum;
using Pedidos.IntegrationTests.Suporte;
using Shouldly;

namespace Pedidos.IntegrationTests.TempoReal;

/// <summary>
/// O lado HTTP de GET /orders/stream: autenticação, headers, keep-alive, fim pelo token vencido e o
/// limite de conexões abertas. O relógio da API é falso onde o tempo importa: nenhum teste espera 15
/// segundos nem 15 minutos de verdade.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class StreamDeStatusTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan ValidadeDoToken = TimeSpan.FromMinutes(15);

    [Fact]
    public async Task Sem_token_responde_401_em_ProblemDetails()
    {
        using var cliente = fabrica.CreateClient();

        await using var stream = await StreamDeTeste.AbrirAsync(cliente, accessToken: null);

        await stream.Resposta.DeveSerProblemaAsync(
            HttpStatusCode.Unauthorized,
            "Sessão ausente ou expirada. Entrar novamente para continuar.");
    }

    [Fact]
    public async Task Com_token_responde_text_event_stream_sem_cache_e_sem_buffer_de_proxy()
    {
        using var cliente = fabrica.CreateClient();
        var sessao = await cliente.AbrirSessaoAsync();

        await using var stream = await StreamDeTeste.AbrirAsync(cliente, sessao.AccessToken);

        stream.Resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        stream.Resposta.Content.Headers.ContentType?.MediaType.ShouldBe("text/event-stream");
        stream.Resposta.Headers.CacheControl.ShouldNotBeNull().NoCache.ShouldBeTrue();
        stream.Resposta.Headers.CacheControl.NoStore.ShouldBeTrue();
        stream.Resposta.Headers.GetValues("X-Accel-Buffering").ShouldBe(["no"]);
        stream.Encerrado.ShouldBeFalse();
    }

    [Fact]
    public async Task Sem_evento_o_stream_manda_um_comentario_de_keep_alive_a_cada_15_segundos()
    {
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var api = ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var conta = Dados.NovaConta();

        await using var stream = await StreamDeTeste.AbrirAsync(cliente, Token(conta, relogio));
        stream.Resposta.StatusCode.ShouldBe(HttpStatusCode.OK);

        await Esperar.AteAsync(
            "o primeiro keep-alive",
            () => stream.Comentarios >= 1,
            aCadaVolta: () => relogio.Advance(StreamDeStatus.IntervaloDoKeepAlive));
        await Esperar.AteAsync(
            "o segundo keep-alive",
            () => stream.Comentarios >= 2,
            aCadaVolta: () => relogio.Advance(StreamDeStatus.IntervaloDoKeepAlive));

        stream.Eventos.ShouldBeEmpty();
        stream.Encerrado.ShouldBeFalse();
        StreamDeStatus.IntervaloDoKeepAlive.ShouldBe(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task Quando_o_access_token_vence_o_servidor_encerra_o_stream_e_a_conexao_sai_do_distribuidor()
    {
        var relogio = new FakeTimeProvider(DateTimeOffset.UtcNow);
        await using var api = ComRelogio(relogio);
        using var cliente = api.CreateClient();
        var distribuidor = api.Services.GetRequiredService<DistribuidorDeStatus>();
        var conta = Dados.NovaConta();

        await using var stream = await StreamDeTeste.AbrirAsync(cliente, Token(conta, relogio));
        stream.Resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        distribuidor.ConexoesAbertas(conta).ShouldBe(1);

        relogio.Advance(ValidadeDoToken - TimeSpan.FromSeconds(1));
        stream.Encerrado.ShouldBeFalse();

        relogio.Advance(TimeSpan.FromSeconds(1));
        await Esperar.AteAsync("o servidor encerrar o stream", () => stream.Encerrado);
        await Esperar.AteAsync("a conexão sair do distribuidor", () => distribuidor.ConexoesAbertas(conta) == 0);
    }

    [Fact]
    public async Task Cliente_que_fecha_o_stream_sai_do_distribuidor()
    {
        using var cliente = fabrica.CreateClient();
        var distribuidor = fabrica.Services.GetRequiredService<DistribuidorDeStatus>();
        var conta = Dados.NovaConta();

        var stream = await StreamDeTeste.AbrirAsync(cliente, Token(conta, TimeProvider.System));
        distribuidor.ConexoesAbertas(conta).ShouldBe(1);

        await stream.DisposeAsync();

        await Esperar.AteAsync("a conexão sair do distribuidor", () => distribuidor.ConexoesAbertas(conta) == 0);
    }

    [Fact]
    public async Task Conexao_alem_do_limite_por_usuario_recebe_429_e_a_vaga_volta_quando_um_stream_fecha()
    {
        await using var api = fabrica.WithWebHostBuilder(builder =>
            builder.UseSetting("LimitesDeRequisicao:ConexoesDeTempoRealPorUsuario", "2"));
        using var cliente = api.CreateClient();
        var token = Token(Dados.NovaConta(), TimeProvider.System);

        await using var primeira = await StreamDeTeste.AbrirAsync(cliente, token);
        var segunda = await StreamDeTeste.AbrirAsync(cliente, token);
        await using (var terceira = await StreamDeTeste.AbrirAsync(cliente, token))
        {
            primeira.Resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
            segunda.Resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
            await terceira.Resposta.DeveSerProblemaAsync(
                HttpStatusCode.TooManyRequests,
                "Muitas requisições. Aguardar antes de tentar novamente.");

            // A vaga não volta com o tempo, e sim quando um stream fecha: não há espera a sugerir.
            terceira.Resposta.Headers.RetryAfter.ShouldBeNull();
        }

        // O limite é por usuário: outro usuário abre o dele normalmente.
        await using (var deOutroUsuario = await StreamDeTeste.AbrirAsync(cliente, Token(Dados.NovaConta(), TimeProvider.System)))
        {
            deOutroUsuario.Resposta.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await segunda.DisposeAsync();

        await Esperar.AteAsync("a vaga voltar depois que um stream fecha", async () =>
        {
            await using var nova = await StreamDeTeste.AbrirAsync(cliente, token);
            return nova.Resposta.StatusCode == HttpStatusCode.OK;
        });
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> ComRelogio(FakeTimeProvider relogio) =>
        fabrica.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(servicos => servicos.AddSingleton<TimeProvider>(relogio)));

    // O token é validado pelo relógio de verdade e vence, para o stream, pelo relógio da API.
    private static string Token(ContaId conta, TimeProvider relogio) =>
        TokenDeTeste.Emitir(Guid.CreateVersion7(), conta.Valor, relogio.GetUtcNow().UtcDateTime + ValidadeDoToken);
}
