namespace Pedidos.Domain.Comum;

/// <summary>A regra de texto que todo nome do domínio segue (cliente, produto, conta e usuário).</summary>
public static class TextoDeNome
{
    public const int TamanhoMaximo = 120;

    /// <summary>
    /// O nome como é guardado: sem espaços nas pontas e com um espaço só entre as palavras. "  Maria
    /// Souza " vira "Maria Souza".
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

    private static string Normalizar(string texto) =>
        string.Join(' ', texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
