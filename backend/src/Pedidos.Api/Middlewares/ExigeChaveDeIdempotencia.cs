namespace Pedidos.Api.Middlewares;

/// <summary>Marca a rota que só atende com a Idempotency-Key. O contrato OpenAPI lê esta marca.</summary>
public sealed class ExigeChaveDeIdempotencia
{
    public static readonly ExigeChaveDeIdempotencia Marca = new();

    private ExigeChaveDeIdempotencia()
    {
    }
}
