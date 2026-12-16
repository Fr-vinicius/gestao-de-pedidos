namespace Pedidos.Application.Comum;

/// <summary>
/// O que a reserva de uma Idempotency-Key encontrou. Sem resposta guardada, a chave é nova e a
/// requisição segue. Com resposta guardada, a requisição já foi atendida e a resposta é só repetida.
/// </summary>
public sealed record ReservaDeChave(RespostaGuardada? RespostaGuardada)
{
    public static readonly ReservaDeChave Nova = new((RespostaGuardada?)null);
}
