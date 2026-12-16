using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

/// <summary>
/// Qual pedaço de uma lista foi pedido. Sem página, é a primeira; sem tamanho, é o maior permitido.
/// Toda lista da API usa esta mesma regra.
/// </summary>
public sealed record Paginacao
{
    public const int PrimeiraPagina = 1;

    // Com o maior tamanho, a última página ainda começa numa posição que cabe em um inteiro.
    public const int UltimaPagina = 100_000;

    public const int TamanhoMaximo = 100;

    private Paginacao(int pagina, int tamanho)
    {
        Pagina = pagina;
        Tamanho = tamanho;
    }

    public int Pagina { get; }

    public int Tamanho { get; }

    /// <summary>Quantos itens ficam antes desta página.</summary>
    public int Pular => (Pagina - 1) * Tamanho;

    public static Resultado<Paginacao> Criar(int? pagina, int? tamanho)
    {
        if (ValidarPagina(pagina) is { Falhou: true } paginaInvalida)
        {
            return paginaInvalida.Erro;
        }

        if (ValidarTamanho(tamanho) is { Falhou: true } tamanhoInvalido)
        {
            return tamanhoInvalido.Erro;
        }

        return Resultado.Ok(new Paginacao(pagina ?? PrimeiraPagina, tamanho ?? TamanhoMaximo));
    }

    public static Resultado ValidarPagina(int? pagina) =>
        pagina is null or (>= PrimeiraPagina and <= UltimaPagina)
            ? Resultado.Ok()
            : Resultado.Falha(ErrosDePaginacao.PaginaInvalida);

    public static Resultado ValidarTamanho(int? tamanho) =>
        tamanho is null or (>= 1 and <= TamanhoMaximo)
            ? Resultado.Ok()
            : Resultado.Falha(ErrosDePaginacao.TamanhoInvalido);
}
