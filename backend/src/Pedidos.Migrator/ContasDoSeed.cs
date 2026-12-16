using Microsoft.Extensions.Configuration;

namespace Pedidos.Migrator;

/// <summary>As contas de demonstração pedidas pelas variáveis de ambiente, como chegaram.</summary>
internal static class ContasDoSeed
{
    public const string Secao = "Seed";

    private const int Quantidade = 2;

    /// <summary>Com o seed desligado, nenhuma. Conta sem e-mail ou sem senha fica de fora.</summary>
    public static IReadOnlyList<ContaDoSeed> Ler(IConfiguration configuracao)
    {
        var seed = configuracao.GetSection(Secao);
        if (!bool.TryParse(seed["Demo"], out var ligado) || !ligado)
        {
            return [];
        }

        var contas = new List<ContaDoSeed>();
        for (var numero = 1; numero <= Quantidade; numero++)
        {
            var email = seed[$"Email{numero}"];
            var senha = seed[$"Senha{numero}"];

            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(senha))
            {
                contas.Add(new ContaDoSeed(numero, email, senha));
            }
        }

        return contas;
    }
}
