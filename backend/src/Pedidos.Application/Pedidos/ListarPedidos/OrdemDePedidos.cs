using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.ListarPedidos;

/// <summary>
/// A ordem da lista de pedidos, lida do formato campo:direcao (por exemplo, valor:asc). Sem ordem
/// informada, os mais recentes vêm primeiro.
/// </summary>
public sealed record OrdemDePedidos
{
    public static readonly OrdemDePedidos Padrao = new(CampoDeOrdem.DataCriacao, decrescente: true);

    // Os nomes dos campos são os do JSON do pedido.
    private static readonly Dictionary<string, CampoDeOrdem> Campos = new(StringComparer.Ordinal)
    {
        ["data_criacao"] = CampoDeOrdem.DataCriacao,
        ["valor"] = CampoDeOrdem.Valor,
        ["cliente"] = CampoDeOrdem.Cliente,
        ["produto"] = CampoDeOrdem.Produto,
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

        return FormatoDeOrdem.TentarLer(ordem, Campos, out var campo, out var decrescente)
            ? Resultado.Ok(new OrdemDePedidos(campo, decrescente))
            : ErrosDeFiltroDePedidos.OrdemInvalida;
    }
}
