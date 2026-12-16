using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using Pedidos.Api.Endpoints.Pedidos;
using Pedidos.Application.Pedidos.Integracao;
using Pedidos.Domain.Comum;

namespace Pedidos.Api.TempoReal;

/// <summary>
/// A resposta de GET /orders/stream, em Server-Sent Events: um evento "status" por aviso da conta e um
/// comentário de keep-alive depois de cada intervalo sem evento. Termina quando o cliente sai, quando a
/// API para, quando o access token vence ou quando o distribuidor encerra a conexão. Em todos os casos
/// a conexão sai do distribuidor.
/// </summary>
/// <remarks>
/// Escrito à mão porque o resultado nativo do .NET 10 (TypedResults.ServerSentEvents) não escreve
/// comentário, e o keep-alive do contrato é um comentário, que o leitor de SSE ignora.
/// </remarks>
public sealed class StreamDeStatus(DistribuidorDeStatus distribuidor, ContaId conta, DateTimeOffset expiraEm) : IResult
{
    public const string TipoDeConteudo = "text/event-stream";

    public static readonly TimeSpan IntervaloDoKeepAlive = TimeSpan.FromSeconds(15);

    private static readonly byte[] KeepAlive = ": keep-alive\n\n"u8.ToArray();
    private static readonly byte[] InicioDoEvento = "event: status\ndata: "u8.ToArray();
    private static readonly byte[] FimDoEvento = "\n\n"u8.ToArray();

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var servicos = httpContext.RequestServices;
        var relogio = servicos.GetRequiredService<TimeProvider>();
        var json = servicos.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        var parada = servicos.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

        var resposta = httpContext.Response;
        resposta.ContentType = TipoDeConteudo;
        resposta.Headers.CacheControl = "no-cache, no-store";
        // Proxy no caminho (o Nginx lê este header) entrega cada evento na hora, sem juntar em blocos.
        resposta.Headers["X-Accel-Buffering"] = "no";
        httpContext.Features.GetRequiredFeature<IHttpResponseBodyFeature>().DisableBuffering();

        var restante = expiraEm - relogio.GetUtcNow();
        using var vencimento = new CancellationTokenSource(restante > TimeSpan.Zero ? restante : TimeSpan.Zero, relogio);
        using var fim = CancellationTokenSource.CreateLinkedTokenSource(httpContext.RequestAborted, parada, vencimento.Token);

        // Registrada antes de os headers saírem: quem recebe o 200 já está na lista do distribuidor.
        var conexao = distribuidor.Conectar(conta);
        try
        {
            // Os headers saem já, sem esperar o primeiro evento: é o 200 que diz à tela que o stream abriu.
            await resposta.StartAsync(fim.Token);
            await resposta.Body.FlushAsync(fim.Token);
            await TransmitirAsync(conexao.Avisos, resposta.Body, json, relogio, fim.Token);
        }
        catch (OperationCanceledException) when (fim.IsCancellationRequested)
        {
            // Fim esperado: o cliente saiu, a API está parando ou o token venceu.
        }
        finally
        {
            distribuidor.Desconectar(conexao);
        }
    }

    private static async Task TransmitirAsync(
        ChannelReader<OrderStatusChanged> avisos,
        Stream corpo,
        JsonSerializerOptions json,
        TimeProvider relogio,
        CancellationToken fim)
    {
        var proximoAviso = avisos.WaitToReadAsync(fim).AsTask();

        while (true)
        {
            using var silencio = CancellationTokenSource.CreateLinkedTokenSource(fim);
            var keepAlive = Task.Delay(IntervaloDoKeepAlive, relogio, silencio.Token);

            if (await Task.WhenAny(proximoAviso, keepAlive) == keepAlive)
            {
                fim.ThrowIfCancellationRequested();
                await EscreverAsync(corpo, fim, KeepAlive);
                continue;
            }

            await silencio.CancelAsync();

            // Falso quando o distribuidor encerrou a conexão: o que estava na fila já foi escrito.
            if (!await proximoAviso)
            {
                return;
            }

            while (avisos.TryRead(out var aviso))
            {
                await EscreverAsync(corpo, fim, InicioDoEvento, JsonSerializer.SerializeToUtf8Bytes(StatusAlteradoResponse.De(aviso), json), FimDoEvento);
            }

            proximoAviso = avisos.WaitToReadAsync(fim).AsTask();
        }
    }

    // Cada evento sai inteiro e na hora: o flush não espera o buffer encher.
    private static async Task EscreverAsync(Stream corpo, CancellationToken fim, params byte[][] partes)
    {
        foreach (var parte in partes)
        {
            await corpo.WriteAsync(parte, fim);
        }

        await corpo.FlushAsync(fim);
    }
}
