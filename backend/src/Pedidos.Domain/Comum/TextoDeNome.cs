namespace Pedidos.Domain.Comum;

/// <summary>A regra de texto que todo nome do domínio segue (cliente, produto, conta e usuário).</summary>
public static class TextoDeNome
{
    public const int TamanhoMaximo = 120;

    /// <summary>
    /// O nome como é guardado: sem espaços nas pontas e com um espaço só entre as palavras. "  Maria
    /// Souza " vira "Maria Souza", e o que se guarda segue a mesma regra do que se compara.
    /// </summary>
    public static Resultado<string> Validar(string? valor)
    {
        var texto = Normalizar(valor ?? string.Empty);

        if (texto.Length == 0)
        {
            return ErrosDeNome.Obrigatorio;
        }

        return texto.Length > TamanhoMaximo
            ? ErrosDeNome.MuitoLongo
            : Resultado.Ok(texto);
    }

    /// <summary>
    /// O nome como é comparado quando o pedido chega em texto: como é guardado, e sem diferenciar
    /// maiúsculas. "  maria   SOUZA " e "Maria Souza" são o mesmo nome.
    /// </summary>
    public static string ParaComparar(string nome) => Normalizar(nome).ToLowerInvariant();

    private static string Normalizar(string texto) =>
        string.Join(' ', texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
