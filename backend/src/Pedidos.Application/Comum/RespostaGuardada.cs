namespace Pedidos.Application.Comum;

/// <summary>A resposta de um POST que criou algo, como foi enviada: o status e o corpo em JSON.</summary>
public sealed record RespostaGuardada(int Status, string Corpo);
