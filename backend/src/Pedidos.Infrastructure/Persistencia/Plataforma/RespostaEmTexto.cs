using System.Text;
using System.Text.Json;
using Pedidos.Application.Comum;

namespace Pedidos.Infrastructure.Persistencia.Plataforma;

/// <summary>
/// Como a resposta de uma Idempotency-Key cabe na coluna de texto: um JSON com o Location e o corpo.
/// O corpo entra e sai letra por letra como foi gerado, para o reenvio devolver a mesma resposta.
/// </summary>
internal static class RespostaEmTexto
{
    private const string Location = "location";
    private const string Corpo = "corpo";

    public static string Escrever(RespostaGuardada resposta)
    {
        using var texto = new MemoryStream();
        using (var json = new Utf8JsonWriter(texto))
        {
            json.WriteStartObject();
            json.WriteString(Location, resposta.Location);
            json.WritePropertyName(Corpo);
            json.WriteRawValue(resposta.Corpo);
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(texto.ToArray());
    }

    public static RespostaGuardada Ler(int status, string texto)
    {
        using var json = JsonDocument.Parse(texto);

        return new RespostaGuardada(
            status,
            json.RootElement.GetProperty(Corpo).GetRawText(),
            json.RootElement.GetProperty(Location).GetString());
    }
}
