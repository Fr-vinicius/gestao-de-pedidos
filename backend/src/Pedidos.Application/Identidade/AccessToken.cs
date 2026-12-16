namespace Pedidos.Application.Identidade;

/// <summary>Token de acesso assinado, que acompanha cada requisição. Curto, porque não pode ser revogado.</summary>
public sealed record AccessToken(string Valor, DateTimeOffset ExpiraEm)
{
    public static readonly TimeSpan Validade = TimeSpan.FromMinutes(15);
}
