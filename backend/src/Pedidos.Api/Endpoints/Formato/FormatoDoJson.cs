using System.Text.Json;

namespace Pedidos.Api.Endpoints.Formato;

public static class FormatoDoJson
{
    /// <summary>O formato do contrato inteiro: campos em snake_case e datas em UTC.</summary>
    public static IServiceCollection AddFormatoDoJson(this IServiceCollection services) =>
        services.ConfigureHttpJsonOptions(json =>
        {
            json.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
            json.SerializerOptions.Converters.Add(new DataEmUtcConverter());
        });
}
