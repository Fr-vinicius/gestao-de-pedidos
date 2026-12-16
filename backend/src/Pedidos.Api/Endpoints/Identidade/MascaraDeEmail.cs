namespace Pedidos.Api.Endpoints.Identidade;

/// <summary>O e-mail como vai para o log: a primeira letra e o domínio. Dá para acompanhar um caso sem guardar o endereço.</summary>
public static class MascaraDeEmail
{
    private const string Oculto = "***";

    public static string Aplicar(string? email)
    {
        var endereco = (email ?? string.Empty).Trim();
        var arroba = endereco.LastIndexOf('@');

        return arroba <= 0 || arroba == endereco.Length - 1
            ? Oculto
            : $"{endereco[0]}{Oculto}{endereco[arroba..]}";
    }
}
