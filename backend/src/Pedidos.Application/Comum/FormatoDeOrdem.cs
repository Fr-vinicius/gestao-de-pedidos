namespace Pedidos.Application.Comum;

/// <summary>
/// O formato campo:direcao das listas ordenáveis (por exemplo, nome:asc). Cada lista diz os próprios
/// campos, com os nomes do JSON dela; a direção é asc ou desc, em minúsculas.
/// </summary>
public static class FormatoDeOrdem
{
    private const char Separador = ':';

    private static readonly Dictionary<string, bool> Direcoes = new(StringComparer.Ordinal)
    {
        ["asc"] = false,
        ["desc"] = true,
    };

    public static bool TentarLer<TCampo>(
        string ordem,
        IReadOnlyDictionary<string, TCampo> campos,
        out TCampo campo,
        out bool decrescente)
        where TCampo : struct, Enum
    {
        var partes = ordem.Split(Separador);
        campo = default;
        decrescente = false;

        return partes.Length == 2
            && campos.TryGetValue(partes[0], out campo)
            && Direcoes.TryGetValue(partes[1], out decrescente);
    }
}
