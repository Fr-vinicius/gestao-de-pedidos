using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using DiffEngine;

namespace Pedidos.GoldenTests.Formato;

/// <summary>
/// O que muda a cada execução sai do arquivo aprovado; o resto fica como a API escreveu.
/// </summary>
internal static partial class ConfiguracaoDoVerify
{
    [ModuleInitializer]
    public static void Iniciar()
    {
        // O arquivo aprovado é JSON de verdade, como o corpo das respostas.
        VerifierSettings.UseStrictJson();

        // O gate roda sem ninguém olhando: a diferença fica no .received e na saída do teste, sem abrir
        // ferramenta de diff na máquina.
        DiffRunner.Disabled = true;

        // As datas saem do relógio falso, parado num instante fixo: ficam como a API as escreve, e o
        // formato do contrato (UTC, milissegundos, "Z") fica à vista no arquivo.
        VerifierSettings.DontScrubDateTimes();

        // Os ids são novos a cada execução. Cada um vira Guid_1, Guid_2..., e o mesmo id ganha o mesmo
        // número no arquivo inteiro, inclusive dentro de um texto como o Location: dá para ver que o
        // correlation_id é o id do pedido sem fixar valor nenhum.
        VerifierSettings.ScrubInlineGuids();

        VerifierSettings.AddScrubber(SubstituirValoresAleatorios);
    }

    // O traceparent, o access token e o refresh token são aleatórios e nunca se repetem.
    private static void SubstituirValoresAleatorios(StringBuilder texto)
    {
        var trocado = Traceparent().Replace(texto.ToString(), "{traceparent}");
        trocado = AccessToken().Replace(trocado, "{access_token}");
        trocado = RefreshToken().Replace(trocado, "refresh_token={refresh_token}");

        texto.Clear().Append(trocado);
    }

    [GeneratedRegex("00-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}")]
    private static partial Regex Traceparent();

    [GeneratedRegex(@"eyJ[\w-]+\.[\w-]+\.[\w-]+")]
    private static partial Regex AccessToken();

    [GeneratedRegex("refresh_token=[^;\"]+")]
    private static partial Regex RefreshToken();
}
