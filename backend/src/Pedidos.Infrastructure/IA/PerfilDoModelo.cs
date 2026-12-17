using Anthropic.Models.Beta.Messages;

namespace Pedidos.Infrastructure.IA;

/// <summary>
/// Como cada modelo aceito em IA_MODELO é chamado: o raciocínio, o esforço e o modelo de reserva do
/// servidor, cada um na configuração mais rápida que se mostrou correta para escolher ferramenta e
/// repetir números. Os detalhes e a fonte de cada escolha estão em docs/CLAUDE-API.md.
/// </summary>
internal sealed record PerfilDoModelo(RaciocinioDoModelo Raciocinio, bool ComReserva)
{
    public static readonly IReadOnlyDictionary<string, PerfilDoModelo> Aceitos = new Dictionary<string, PerfilDoModelo>(StringComparer.Ordinal)
    {
        // Não desliga o raciocínio: o esforço baixo é o menor que ele aceita.
        ["claude-opus-5-5"] = new(RaciocinioDoModelo.Adaptativo, ComReserva: true),

        // "between_tools" é o desligado deste modelo, aceito só com esforço high ou abaixo, e combina com a reserva.
        ["claude-sonnet-5-5"] = new(RaciocinioDoModelo.EntreFerramentas, ComReserva: true),

        // Adaptativo: com o raciocínio desligado, ele escreveu o raciocínio em inglês no texto da resposta
        // (visto com a chave em 17/12/2026). Não tem reserva do servidor: com ela, a recusa continua
        // recusa, e uma lista de modelos devolve 400.
        ["claude-haiku-5-5"] = new(RaciocinioDoModelo.Adaptativo, ComReserva: false),
    };

    /// <summary>Igual em todos: o menor esforço, que já basta para estas perguntas.</summary>
    public static Effort Esforco => Effort.Low;

    public static PerfilDoModelo De(string modelo) =>
        Aceitos.TryGetValue(modelo, out var perfil)
            ? perfil
            : throw new ArgumentOutOfRangeException(nameof(modelo), modelo, "Modelo sem perfil; a configuração devia ter recusado na subida.");

    /// <summary>O campo thinking da chamada, ou nulo para não enviar o campo.</summary>
    public BetaThinkingConfigParam? Thinking => Raciocinio switch
    {
        RaciocinioDoModelo.Adaptativo => null,
        RaciocinioDoModelo.EntreFerramentas => (BetaThinkingConfigParam)new BetaThinkingConfigBetweenTools(),
        _ => throw new ArgumentOutOfRangeException(nameof(Raciocinio), Raciocinio, "Raciocínio sem campo definido."),
    };
}

internal enum RaciocinioDoModelo
{
    /// <summary>O campo thinking não vai: o modelo decide quanto pensa, dentro do esforço.</summary>
    Adaptativo,

    /// <summary>Sem raciocínio estendido; só as notas curtas entre ferramentas, que voltam como blocos de raciocínio.</summary>
    EntreFerramentas,
}
