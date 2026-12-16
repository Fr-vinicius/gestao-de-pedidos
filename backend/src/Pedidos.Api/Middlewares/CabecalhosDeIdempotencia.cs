namespace Pedidos.Api.Middlewares;

public static class CabecalhosDeIdempotencia
{
    /// <summary>Quem chama gera um UUID por tentativa de criar algo e repete o mesmo em todo reenvio.</summary>
    public const string Chave = "Idempotency-Key";

    /// <summary>Vai na resposta que só repete a de uma requisição anterior com a mesma chave.</summary>
    public const string Repetida = "Idempotent-Replayed";
}
