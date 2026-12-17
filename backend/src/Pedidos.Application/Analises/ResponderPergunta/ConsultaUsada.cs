using System.Text.Json;

namespace Pedidos.Application.Analises.ResponderPergunta;

/// <summary>Uma ferramenta que rodou: o que o modelo pediu e o que o servidor devolveu a ele.</summary>
public sealed record ConsultaUsada(string Ferramenta, JsonElement Argumentos, JsonElement Resultado);
