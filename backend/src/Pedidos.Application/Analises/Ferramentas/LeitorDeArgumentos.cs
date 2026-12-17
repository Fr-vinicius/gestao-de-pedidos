using System.Globalization;
using System.Text.Json;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Analises.Ferramentas;

/// <summary>
/// Confere os argumentos que o modelo mandou contra o schema da ferramenta: o JSON é lido campo a campo,
/// nunca comparado como texto, e campo que o schema não tem é recusado. O primeiro problema fica em
/// <see cref="Erro"/>; depois dele, nada mais é lido.
/// </summary>
public sealed class LeitorDeArgumentos
{
    private readonly JsonElement _argumentos;

    /// <summary>Os campos aceitos são os do schema que o modelo recebeu, e nenhum outro.</summary>
    public LeitorDeArgumentos(JsonElement argumentos, DefinicaoDeFerramenta definicao)
    {
        _argumentos = argumentos;

        if (argumentos.ValueKind != JsonValueKind.Object)
        {
            Erro = ErrosDeArgumento.NaoEObjeto;
            return;
        }

        var aceitos = definicao.Esquema.GetProperty("properties").EnumerateObject().Select(campo => campo.Name).ToList();
        var desconhecido = argumentos.EnumerateObject().Select(campo => campo.Name).FirstOrDefault(nome => !aceitos.Contains(nome, StringComparer.Ordinal));
        if (desconhecido is not null)
        {
            Erro = ErrosDeArgumento.CampoDesconhecido(desconhecido, aceitos);
        }
    }

    public ErroDeDominio? Erro { get; private set; }

    /// <summary>Um dos valores da lista. Ausente, devolve nulo, ou recusa quando o campo é obrigatório.</summary>
    public T? Opcao<T>(string campo, IReadOnlyDictionary<string, T> opcoes, bool obrigatorio = false)
        where T : struct
    {
        var aceitos = opcoes.Keys.ToList();
        if (Ler(campo, obrigatorio ? ErrosDeArgumento.CampoObrigatorio(campo, aceitos) : null) is not { } valor)
        {
            return null;
        }

        if (valor.ValueKind == JsonValueKind.String && valor.GetString() is { } texto && opcoes.TryGetValue(texto, out var opcao))
        {
            return opcao;
        }

        return Recusar<T>(ErrosDeArgumento.OpcaoInvalida(campo, aceitos));
    }

    /// <summary>Um inteiro cortado na faixa aceita, qualquer que seja o número pedido. Ausente, o padrão.</summary>
    public int Inteiro(string campo, int padrao, int minimo, int maximo)
    {
        if (Ler(campo, ausente: null) is not { } valor)
        {
            return padrao;
        }

        if (valor.ValueKind == JsonValueKind.Number && valor.TryGetInt32(out var numero))
        {
            return Math.Clamp(numero, minimo, maximo);
        }

        Erro = ErrosDeArgumento.InteiroInvalido(campo, padrao);
        return padrao;
    }

    public DateOnly? Data(string campo)
    {
        if (Ler(campo, ausente: null) is not { } valor)
        {
            return null;
        }

        if (valor.ValueKind == JsonValueKind.String
            && DateOnly.TryParseExact(valor.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
        {
            return data;
        }

        return Recusar<DateOnly>(ErrosDeArgumento.DataInvalida(campo));
    }

    /// <summary>
    /// O período obrigatório de toda ferramenta, já convertido em datas pelo calendário. As datas só são
    /// lidas no personalizado: nos outros períodos o nome decide, e de e ate enviados junto são ignorados,
    /// nem conferidos. Recusar ali fazia o modelo repetir a mesma chamada até desistir.
    /// </summary>
    public Intervalo Periodo(CalendarioDeAnalise calendario)
    {
        var periodo = Opcao(CamposDeArgumento.Periodo, CamposDeArgumento.Periodos, obrigatorio: true);
        var personalizado = periodo == PeriodoDeAnalise.Personalizado;
        var de = personalizado ? Data(CamposDeArgumento.De) : null;
        var ate = personalizado ? Data(CamposDeArgumento.Ate) : null;
        if (Erro is not null || periodo is not { } escolhido)
        {
            return Intervalo.Tudo;
        }

        var intervalo = calendario.Calcular(escolhido, de, ate);
        if (intervalo.Falhou)
        {
            Erro = intervalo.Erro;
            return Intervalo.Tudo;
        }

        return intervalo.Valor;
    }

    // Nulo vale como ausente: o modelo às vezes escreve o campo opcional com null em vez de omitir. O
    // campo obrigatório traz o erro da ausência, e o opcional, nenhum.
    private JsonElement? Ler(string campo, ErroDeDominio? ausente)
    {
        if (Erro is not null)
        {
            return null;
        }

        if (_argumentos.TryGetProperty(campo, out var valor) && valor.ValueKind != JsonValueKind.Null)
        {
            return valor;
        }

        Erro = ausente;
        return null;
    }

    private T? Recusar<T>(ErroDeDominio erro)
        where T : struct
    {
        Erro = erro;
        return null;
    }
}
