namespace Pedidos.Application.Analises;

/// <summary>Um produto ou um cliente no ranking: quantos pedidos teve no período e quanto somaram.</summary>
public sealed record PosicaoNoRanking(string Nome, int Quantidade, decimal Valor);
