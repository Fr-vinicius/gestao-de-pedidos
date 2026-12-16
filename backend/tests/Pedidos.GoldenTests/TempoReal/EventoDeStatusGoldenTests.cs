using System.Net.Http.Headers;
using System.Text;
using Pedidos.Api.TempoReal;
using Pedidos.GoldenTests.Formato;
using Pedidos.IntegrationTests.Suporte;

namespace Pedidos.GoldenTests.TempoReal;

/// <summary>
/// GET /orders/stream byte a byte, como o leitor de SSE do navegador recebe: os headers, um evento
/// "status" que chegou pela fila da instância e o comentário de keep-alive depois de 15 segundos sem evento.
/// </summary>
[Collection(ColecaoDeBanco.Nome)]
public sealed class EventoDeStatusGoldenTests(BancoFixture banco, ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan PrazoDeLeitura = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Evento_status_e_keep_alive()
    {
        var relogio = RelogioDaApi.NovoRelogio();
        await using var api = fabrica.ComRelogio(relogio);
        await api.EsperarFilaDaInstanciaAsync();
        using var cliente = api.CreateClient();
        var conta = Dados.NovaConta();
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, StreamDeTeste.Rota);
        requisicao.ComToken(TokenDeTeste.Emitir(Guid.CreateVersion7(), conta.Valor, RelogioDaApi.Inicio.UtcDateTime.AddMinutes(15)));
        using var resposta = await cliente.SendAsync(requisicao, HttpCompletionOption.ResponseHeadersRead);
        using var leitor = new StreamReader(await resposta.Content.ReadAsStreamAsync());
        using var prazo = new CancellationTokenSource(PrazoDeLeitura);
        await using var canal = await CanalDeTeste.AbrirAsync(banco.Broker);

        // A data do aviso tem mais precisão que o contrato: o evento a escreve com milissegundos.
        await canal.PublicarAvisoAsync(MensageriaExtensions.NovoAviso(
            conta,
            new DateTime(2026, 12, 17, 14, 32, 6, DateTimeKind.Utc).AddTicks(1_234_567)));
        var evento = await LerAteAProximaLinhaEmBrancoAsync(leitor, prazo.Token);

        var keepAlive = LerAteAProximaLinhaEmBrancoAsync(leitor, prazo.Token);
        await Esperar.AteAsync(
            "o keep-alive",
            () => keepAlive.IsCompleted,
            aCadaVolta: () => relogio.Advance(StreamDeStatus.IntervaloDoKeepAlive));

        // Os headers como vieram, sem passar pelo parser do HttpClient, que reordena o Cache-Control.
        var texto = new StringBuilder()
            .Append($"HTTP {(int)resposta.StatusCode}\n")
            .Append($"Content-Type: {Header(resposta.Content.Headers, "Content-Type")}\n")
            .Append($"Cache-Control: {Header(resposta.Headers, "Cache-Control")}\n")
            .Append($"X-Accel-Buffering: {Header(resposta.Headers, "X-Accel-Buffering")}\n")
            .Append('\n')
            .Append(evento)
            .Append(await keepAlive);
        await Verify(texto.ToString());
    }

    private static string Header(HttpHeaders headers, string nome) =>
        headers.NonValidated.TryGetValues(nome, out var valores) ? valores.ToString() : string.Empty;

    // Lê caractere a caractere, sem trocar a quebra de linha: o separador de eventos do SSE faz parte do contrato.
    private static async Task<string> LerAteAProximaLinhaEmBrancoAsync(StreamReader leitor, CancellationToken prazo)
    {
        var bloco = new StringBuilder();
        var caractere = new char[1];

        while (bloco.Length < 2 || bloco[^1] != '\n' || bloco[^2] != '\n')
        {
            if (await leitor.ReadAsync(caractere, prazo) == 0)
            {
                throw new EndOfStreamException($"O stream terminou no meio de um bloco: {bloco}");
            }

            bloco.Append(caractere[0]);
        }

        return bloco.ToString();
    }
}
