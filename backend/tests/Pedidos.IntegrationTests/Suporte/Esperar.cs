using Shouldly;

namespace Pedidos.IntegrationTests.Suporte;

/// <summary>
/// Espera por condição, com prazo, o que acontece em outro processo ou em outra thread: a mensagem
/// chegar, o pedido mudar de status. Nunca por tempo fixo.
/// </summary>
internal static class Esperar
{
    private static readonly TimeSpan PrazoPadrao = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan IntervaloEntreConsultas = TimeSpan.FromMilliseconds(50);

    /// <param name="aCadaVolta">O que fazer antes de consultar de novo, como andar o relógio falso do worker.</param>
    public static async Task AteAsync(
        string oQue,
        Func<Task<bool>> condicao,
        Action? aCadaVolta = null,
        TimeSpan? prazo = null)
    {
        var limite = DateTimeOffset.UtcNow + (prazo ?? PrazoPadrao);

        while (!await condicao())
        {
            if (DateTimeOffset.UtcNow > limite)
            {
                throw new ShouldAssertException($"Prazo esgotado esperando: {oQue}.");
            }

            aCadaVolta?.Invoke();
            await Task.Delay(IntervaloEntreConsultas);
        }
    }

    public static Task AteAsync(string oQue, Func<bool> condicao, Action? aCadaVolta = null, TimeSpan? prazo = null) =>
        AteAsync(oQue, () => Task.FromResult(condicao()), aCadaVolta, prazo);
}
