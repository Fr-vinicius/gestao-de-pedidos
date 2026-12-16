namespace Pedidos.Domain.Comum;

/// <summary>Endereço de e-mail, guardado em minúsculas e sem espaços nas pontas.</summary>
public sealed record Email
{
    public const int TamanhoMaximo = 254;

    private Email(string endereco) => Endereco = endereco;

    public string Endereco { get; }

    public static Resultado<Email> Criar(string? endereco)
    {
        var normalizado = (endereco ?? string.Empty).Trim().ToLowerInvariant();

        return TemFormatoValido(normalizado)
            ? Resultado.Ok(new Email(normalizado))
            : ErrosDeEmail.Invalido;
    }

    public override string ToString() => Endereco;

    // Conferência de formato, e não de existência: uma parte local, um arroba e um domínio com ponto.
    private static bool TemFormatoValido(string endereco)
    {
        if (endereco.Length is 0 or > TamanhoMaximo || endereco.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var arroba = endereco.IndexOf('@');
        if (arroba <= 0 || arroba != endereco.LastIndexOf('@'))
        {
            return false;
        }

        var dominio = endereco[(arroba + 1)..];
        var ponto = dominio.LastIndexOf('.');

        return ponto > 0 && ponto < dominio.Length - 1 && !dominio.Contains("..", StringComparison.Ordinal);
    }
}
