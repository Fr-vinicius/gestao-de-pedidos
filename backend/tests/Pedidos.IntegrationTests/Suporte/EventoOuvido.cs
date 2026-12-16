using System.Text.Json;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>Um evento de Server-Sent Events como chegou: o tipo (linha "event") e o JSON da linha "data".</summary>
internal sealed record EventoOuvido(string Tipo, JsonElement Dados);
