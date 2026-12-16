using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// GET /orders/stream aberto como o frontend vai abrir, com o token no header, e lido em segundo plano
/// linha a linha: cada evento e cada comentário, na ordem em que chegaram.
/// </summary>
internal sealed class StreamDeTeste : IAsyncDisposable
{
    public const string Rota = "/orders/stream";

    private readonly ConcurrentQueue<EventoOuvido> _eventos = new();
    private readonly CancellationTokenSource _parada = new();
    private readonly Task _leitura;
    private int _comentarios;

    private StreamDeTeste(HttpResponseMessage resposta)
    {
        Resposta = resposta;
        _leitura = resposta.StatusCode == HttpStatusCode.OK ? LerAsync() : Task.CompletedTask;
    }

    public HttpResponseMessage Resposta { get; }

    public IReadOnlyCollection<EventoOuvido> Eventos => _eventos;

    /// <summary>Os comentários (": keep-alive") recebidos até agora.</summary>
    public int Comentarios => Volatile.Read(ref _comentarios);

    /// <summary>O servidor terminou a resposta.</summary>
    public bool Encerrado => _leitura.IsCompleted;

    /// <summary>Os eventos "status" de um pedido, na ordem em que chegaram.</summary>
    public List<JsonElement> DoPedido(Guid pedido) =>
        [.. _eventos.Where(evento => evento.Dados.GetProperty("pedido_id").GetGuid() == pedido).Select(evento => evento.Dados)];

    public static async Task<StreamDeTeste> AbrirAsync(HttpClient cliente, string? accessToken)
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, Rota);
        requisicao.ComToken(accessToken);

        return new StreamDeTeste(await cliente.SendAsync(requisicao, HttpCompletionOption.ResponseHeadersRead));
    }

    public async ValueTask DisposeAsync()
    {
        await _parada.CancelAsync();
        Resposta.Dispose();

        try
        {
            await _leitura;
        }
        catch (Exception erro) when (erro is OperationCanceledException or IOException or ObjectDisposedException)
        {
            // O teste fechou o stream: a leitura em andamento termina com o cancelamento.
        }

        _parada.Dispose();
    }

    private async Task LerAsync()
    {
        await using var corpo = await Resposta.Content.ReadAsStreamAsync(_parada.Token);
        using var leitor = new StreamReader(corpo);

        string? tipo = null;
        var dados = new List<string>();

        while (await leitor.ReadLineAsync(_parada.Token) is { } linha)
        {
            if (linha.StartsWith(':'))
            {
                Interlocked.Increment(ref _comentarios);
            }
            else if (linha.StartsWith("event: ", StringComparison.Ordinal))
            {
                tipo = linha["event: ".Length..];
            }
            else if (linha.StartsWith("data: ", StringComparison.Ordinal))
            {
                dados.Add(linha["data: ".Length..]);
            }
            else if (linha.Length == 0 && dados.Count > 0)
            {
                using var documento = JsonDocument.Parse(string.Join('\n', dados));
                _eventos.Enqueue(new EventoOuvido(tipo ?? "message", documento.RootElement.Clone()));
                tipo = null;
                dados.Clear();
            }
        }
    }
}
