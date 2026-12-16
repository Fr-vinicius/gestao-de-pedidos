namespace Pedidos.Application.Tests.Suporte;

/// <summary>Uma medida registrada por um instrumento, com os atributos dela.</summary>
internal sealed record Medicao(string Instrumento, double Valor, IReadOnlyDictionary<string, object?> Atributos);
