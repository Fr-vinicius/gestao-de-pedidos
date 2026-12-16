namespace Pedidos.Domain.Comum;

/// <summary>A regra de texto que todo nome do domínio segue (cliente, produto, conta e usuário).</summary>
public static class TextoDeNome
{
    public const int TamanhoMaximo = 120;

    public static Resultado<string> Validar(string? valor)
    {
        var texto = (valor ?? string.Empty).Trim();

        if (texto.Length == 0)
        {
            return ErrosDeNome.Obrigatorio;
        }

        return texto.Length > TamanhoMaximo
            ? ErrosDeNome.MuitoLongo
            : Resultado.Ok(texto);
    }
}
