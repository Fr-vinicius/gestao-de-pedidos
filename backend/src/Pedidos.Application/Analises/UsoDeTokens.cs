namespace Pedidos.Application.Analises;

/// <summary>Os tokens que uma volta, ou a pergunta inteira, consumiu. Vão para o log, nunca para a resposta.</summary>
public sealed record UsoDeTokens(long Entrada, long Saida)
{
    public static readonly UsoDeTokens Nenhum = new(0, 0);

    public static UsoDeTokens operator +(UsoDeTokens um, UsoDeTokens outro) =>
        new(um.Entrada + outro.Entrada, um.Saida + outro.Saida);
}
