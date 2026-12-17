using System.Text.Json;

namespace Pedidos.Application.Analises;

/// <summary>Uma ferramenta que o modelo pediu, com os argumentos como ele os escreveu: ainda não conferidos.</summary>
public sealed record PedidoDeFerramenta(string Id, string Nome, JsonElement Argumentos);
