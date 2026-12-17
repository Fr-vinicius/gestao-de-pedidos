using System.Globalization;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Os valores já formatados em pt-BR, como a tela mostra, para o modelo só repetir e nunca converter. Os
/// separadores são fixos aqui, e não lidos da cultura do sistema: o contêiner pode rodar sem os dados de
/// cultura, e o texto da resposta não pode mudar com isso.
/// </summary>
public static class FormatoPtBr
{
    private static readonly NumberFormatInfo Numeros = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
    };

    public static string Moeda(decimal valor) => $"R$ {valor.ToString("N2", Numeros)}";

    public static string DataEHora(DateTimeOffset instante) =>
        TimeZoneInfo.ConvertTime(instante, CalendarioDeAnalise.Fuso).ToString("dd/MM/yy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>"45 s", "4 min 12 s", "2 h 5 min", "3 d 4 h": as duas maiores unidades, sem as que são zero.</summary>
    public static string Duracao(double segundos)
    {
        var total = TimeSpan.FromSeconds(Math.Round(segundos));
        (int Valor, string Unidade)[] partes = total switch
        {
            { TotalDays: >= 1 } => [((int)total.TotalDays, "d"), (total.Hours, "h")],
            { TotalHours: >= 1 } => [(total.Hours, "h"), (total.Minutes, "min")],
            { TotalMinutes: >= 1 } => [(total.Minutes, "min"), (total.Seconds, "s")],
            _ => [(total.Seconds, "s")],
        };

        var comValor = partes.Where(parte => parte.Valor > 0).Select(parte => $"{parte.Valor} {parte.Unidade}").ToList();

        return comValor.Count == 0 ? "0 s" : string.Join(' ', comValor);
    }
}
