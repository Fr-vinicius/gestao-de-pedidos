using Pedidos.Application.Comum;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Catalogo.ListarProdutos;

/// <summary>
/// A ordem da lista de produtos, lida do formato campo:direcao (por exemplo, preco:desc). Sem ordem
/// informada, a lista sai por nome, de A a Z.
/// </summary>
public sealed record OrdemDeProdutos
{
    public static readonly OrdemDeProdutos Padrao = new(CampoDeOrdemDeProdutos.Nome, decrescente: false);

    // Os nomes dos campos são os do JSON do produto.
    private static readonly Dictionary<string, CampoDeOrdemDeProdutos> Campos = new(StringComparer.Ordinal)
    {
        ["nome"] = CampoDeOrdemDeProdutos.Nome,
        ["preco"] = CampoDeOrdemDeProdutos.Preco,
        ["criado_em"] = CampoDeOrdemDeProdutos.CriadoEm,
    };

    private OrdemDeProdutos(CampoDeOrdemDeProdutos campo, bool decrescente)
    {
        Campo = campo;
        Decrescente = decrescente;
    }

    public CampoDeOrdemDeProdutos Campo { get; }

    public bool Decrescente { get; }

    public static Resultado<OrdemDeProdutos> Criar(string? ordem)
    {
        if (string.IsNullOrWhiteSpace(ordem))
        {
            return Resultado.Ok(Padrao);
        }

        return FormatoDeOrdem.TentarLer(ordem, Campos, out var campo, out var decrescente)
            ? Resultado.Ok(new OrdemDeProdutos(campo, decrescente))
            : ErrosDeFiltroDeProdutos.OrdemInvalida;
    }
}
