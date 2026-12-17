using System.Text.Json;

namespace Pedidos.Api.Endpoints.Analises;

public sealed record ConsultaUsadaResponse(string Ferramenta, JsonElement Argumentos, JsonElement Resultado);
