using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.ListarPedidos;

/// <summary>
/// A ordem da lista de pedidos, lida do formato campo:direcao (por exemplo, valor:asc). Sem ordem
/// informada, os mais recentes vêm primeiro.
/// </summary>
public sealed record OrdemDePedidos
{
    public static readonly OrdemDePedidos Padrao = new(CampoDeOrdem.DataCriacao, decrescente: true);

    private const char Separador = ':';

    // Os nomes dos campos são os do JSON do pedido.
    private static readonly Dictionary<string, CampoDeOrdem> Campos = new(StringComparer.Ordinal)
    {
        ["data_criacao"] = CampoDeOrdem.DataCriacao,
        ["valor"] = CampoDeOrdem.Valor,
        ["cliente"] = CampoDeOrdem.Cliente,
        ["produto"] = CampoDeOrdem.Produto,
    };

    private static readonly Dictionary<string, bool> Direcoes = new(StringComparer.Ordinal)
    {
        ["asc"] = false,
        ["desc"] = true,
    };

    private OrdemDePedidos(CampoDeOrdem campo, bool decrescente)
    {
        Campo = campo;
        Decrescente = decrescente;
    }

    public CampoDeOrdem Campo { get; }

    public bool Decrescente { get; }

    public static Resultado<OrdemDePedidos> Criar(string? ordem)
    {
        if (string.IsNullOrWhiteSpace(ordem))
        {
            return Resultado.Ok(Padrao);
        }

        var partes = ordem.Split(Separador);

        return partes.Length == 2
            && Campos.TryGetValue(partes[0], out var campo)
            && Direcoes.TryGetValue(partes[1], out var decrescente)
            ? Resultado.Ok(new OrdemDePedidos(campo, decrescente))
            : ErrosDeFiltroDePedidos.OrdemInvalida;
    }
}
