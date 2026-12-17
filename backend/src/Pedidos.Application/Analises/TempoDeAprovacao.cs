namespace Pedidos.Application.Analises;

/// <summary>A média, em segundos, e quantos pedidos entraram nela. Sem pedido finalizado no período, não há média.</summary>
public sealed record TempoDeAprovacao(double? MediaEmSegundos, int Quantidade);
