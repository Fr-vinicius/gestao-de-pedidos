using System.Text.Json;

namespace Pedidos.Application.Analises;

/// <summary>Uma ferramenta como o modelo a vê: o nome, para que serve e o JSON Schema dos argumentos.</summary>
public sealed record DefinicaoDeFerramenta(string Nome, string Descricao, JsonElement Esquema);
