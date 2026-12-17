namespace Pedidos.Infrastructure.IA;

/// <summary>
/// O modelo vem de IA:Modelo (IA_MODELO no .env), e a chave, da variável ANTHROPIC_API_KEY, que o compose
/// repassa. Sem chave, o módulo de perguntas fica desligado e o resto do sistema funciona.
/// </summary>
public sealed class OpcoesDaIa
{
    public const string Secao = "IA";
    public const string VariavelDaChave = "ANTHROPIC_API_KEY";

    public string Modelo { get; set; } = "claude-haiku-5-5";

    public string? ChaveDaApi { get; set; }
}
