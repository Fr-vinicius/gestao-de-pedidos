using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pedidos.Api.Endpoints.Formato;

/// <summary>
/// Toda data do contrato sai do mesmo jeito: em UTC, com milissegundos e terminada em "Z". Sem isto a
/// mesma data sairia com sete casas de segundo na resposta de quem criou e com seis na de quem leu
/// do banco, e a resposta repetida pela idempotência não bateria com a consulta.
/// </summary>
internal sealed class DataEmUtcConverter : JsonConverter<DateTimeOffset>
{
    private const string Formato = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset();

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString(Formato, CultureInfo.InvariantCulture));
}
