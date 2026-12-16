namespace Pedidos.Application.Comum;

/// <summary>
/// Os dois filtros das listas de cadastro: um trecho do nome (busca) e o nome inteiro (nome). Nenhum
/// diferencia maiúsculas, e por isso os dois textos já ficam em minúsculas. Texto em branco é filtro ausente.
/// </summary>
public sealed record FiltroPorNome
{
    private FiltroPorNome(string? trecho, string? nomeExato)
    {
        Trecho = trecho;
        NomeExato = nomeExato;
    }

    public string? Trecho { get; }

    public string? NomeExato { get; }

    public static FiltroPorNome De(string? busca, string? nome) => new(Normalizar(busca), Normalizar(nome));

    private static string? Normalizar(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim().ToLowerInvariant();
}
