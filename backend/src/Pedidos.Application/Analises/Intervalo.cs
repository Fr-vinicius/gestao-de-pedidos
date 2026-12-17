namespace Pedidos.Application.Analises;

/// <summary>
/// Um período de análise: os dias no fuso da loja, de <see cref="De"/> a <see cref="Ate"/>, e os mesmos
/// limites em UTC, de <see cref="Inicio"/> (incluído) a <see cref="Fim"/> (excluído), que é como a data do
/// pedido está gravada. Sem limites, vale tudo.
/// </summary>
public sealed record Intervalo(DateOnly? De, DateOnly? Ate, DateTimeOffset? Inicio, DateTimeOffset? Fim)
{
    public static readonly Intervalo Tudo = new(null, null, null, null);
}
