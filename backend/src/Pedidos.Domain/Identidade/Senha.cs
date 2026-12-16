using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

/// <summary>
/// Senha escolhida no cadastro, ainda em texto. Existe só até virar hash: nunca é gravada nem
/// aparece em log.
/// </summary>
public sealed record Senha
{
    public const int TamanhoMinimo = 8;
    public const int TamanhoMaximo = 128;

    private Senha(string texto) => Texto = texto;

    public string Texto { get; }

    public static Resultado<Senha> Criar(string? texto) =>
        texto is { Length: >= TamanhoMinimo and <= TamanhoMaximo }
            ? Resultado.Ok(new Senha(texto))
            : ErrosDeSenha.TamanhoInvalido;

    // O record imprimiria o texto da senha: quem escrever uma senha num log por engano grava só isto.
    public override string ToString() => "***";
}
