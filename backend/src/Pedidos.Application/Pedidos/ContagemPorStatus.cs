namespace Pedidos.Application.Pedidos;

/// <summary>Quantos pedidos a conta tem em cada status. Status sem pedido conta zero.</summary>
public sealed record ContagemPorStatus(int Pendente, int Processando, int Finalizado);
