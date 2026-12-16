using System.Net;
using Pedidos.Api.Endpoints;

namespace Pedidos.Api;

// A imagem aspnet não traz curl nem wget, então o HEALTHCHECK do contêiner chama o próprio executável com --healthcheck.
public static class VerificacaoDeSaude
{
    public const string Argumento = "--healthcheck";

    private static readonly Uri Endereco = new($"http://localhost:8080{SaudeEndpoints.RotaDeProntidao}");
    private static readonly TimeSpan TempoLimite = TimeSpan.FromSeconds(3);

    public static bool FoiSolicitada(string[] args) => args.Contains(Argumento);

    public static async Task<int> ExecutarAsync()
    {
        using var cliente = new HttpClient { Timeout = TempoLimite };

        try
        {
            using var resposta = await cliente.GetAsync(Endereco);
            return resposta.StatusCode == HttpStatusCode.OK ? 0 : 1;
        }
        catch (Exception excecao) when (excecao is HttpRequestException or TaskCanceledException)
        {
            return 1;
        }
    }
}
