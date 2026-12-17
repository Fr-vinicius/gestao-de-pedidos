using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Transforma o período que o modelo escolheu em datas. "Hoje" e "este mês" são os do relógio da loja,
/// no fuso America/Sao_Paulo, e não os do UTC: às 22h de São Paulo já é amanhã em UTC.
/// </summary>
public sealed class CalendarioDeAnalise(TimeProvider relogio)
{
    public static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public DateOnly Hoje => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(relogio.GetUtcNow(), Fuso).DateTime);

    public Resultado<Intervalo> Calcular(PeriodoDeAnalise periodo, DateOnly? de, DateOnly? ate)
    {
        if (periodo != PeriodoDeAnalise.Personalizado && (de is not null || ate is not null))
        {
            return ErrosDeArgumento.DatasForaDoPersonalizado;
        }

        var hoje = Hoje;
        var inicioDoMes = new DateOnly(hoje.Year, hoje.Month, 1);

        return periodo switch
        {
            PeriodoDeAnalise.Hoje => Entre(hoje, hoje),
            PeriodoDeAnalise.Ontem => Entre(hoje.AddDays(-1), hoje.AddDays(-1)),
            PeriodoDeAnalise.Ultimos7Dias => Entre(hoje.AddDays(-6), hoje),
            PeriodoDeAnalise.EsteMes => Entre(inicioDoMes, hoje),
            PeriodoDeAnalise.MesPassado => Entre(inicioDoMes.AddMonths(-1), inicioDoMes.AddDays(-1)),
            PeriodoDeAnalise.Personalizado => Personalizado(de, ate, hoje),
            PeriodoDeAnalise.Tudo => Resultado.Ok(Intervalo.Tudo),
            _ => throw new ArgumentOutOfRangeException(nameof(periodo), periodo, "Período sem intervalo definido."),
        };
    }

    // Não há pedido no futuro: o fim depois de hoje é cortado em hoje, seja qual for a data pedida.
    private static Resultado<Intervalo> Personalizado(DateOnly? de, DateOnly? ate, DateOnly hoje)
    {
        if (de is not { } inicio || ate is not { } fim)
        {
            return ErrosDeArgumento.DatasDoPersonalizado;
        }

        var fimCortado = fim > hoje ? hoje : fim;

        return inicio > fimCortado ? ErrosDeArgumento.IntervaloInvertido : Entre(inicio, fimCortado);
    }

    private static Resultado<Intervalo> Entre(DateOnly de, DateOnly ate) =>
        Resultado.Ok(new Intervalo(de, ate, InicioDoDia(de), InicioDoDia(ate.AddDays(1))));

    private static DateTimeOffset InicioDoDia(DateOnly dia)
    {
        var meiaNoite = dia.ToDateTime(TimeOnly.MinValue);

        return new DateTimeOffset(meiaNoite, Fuso.GetUtcOffset(meiaNoite)).ToUniversalTime();
    }
}
