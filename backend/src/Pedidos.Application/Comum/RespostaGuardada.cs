namespace Pedidos.Application.Comum;

/// <summary>
/// A resposta de um POST que criou algo, como foi enviada: o status, o corpo em JSON e o Location do
/// recurso criado, quando a resposta o leva.
/// </summary>
public sealed record RespostaGuardada(int Status, string Corpo, string? Location);
