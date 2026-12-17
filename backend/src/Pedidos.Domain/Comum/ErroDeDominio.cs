namespace Pedidos.Domain.Comum;

/// <summary>
/// Falha esperada de uma operação. O tipo decide o tratamento, o código é estável e serve a quem
/// consome a API, e a mensagem é a que a pessoa lê.
/// </summary>
public sealed record ErroDeDominio(TipoDeErro Tipo, string Codigo, string Mensagem)
{
    private static readonly IReadOnlyDictionary<string, object?> SemDados = new Dictionary<string, object?>();

    /// <summary>O que fazer para corrigir, quando a mensagem sozinha não basta.</summary>
    public string? Detalhe { get; init; }

    /// <summary>
    /// O que quem recebe o erro precisa para corrigir a requisição (o campo, os cadastros entre os quais
    /// escolher), pelo nome com que sai na resposta. Quase todo erro não tem nenhum.
    /// </summary>
    public IReadOnlyDictionary<string, object?> Dados { get; init; } = SemDados;

    public static ErroDeDominio Validacao(string codigo, string mensagem) =>
        new(TipoDeErro.Validacao, codigo, mensagem);

    public static ErroDeDominio RegraDeNegocio(string codigo, string mensagem) =>
        new(TipoDeErro.RegraDeNegocio, codigo, mensagem);

    public static ErroDeDominio NaoEncontrado(string codigo, string mensagem) =>
        new(TipoDeErro.NaoEncontrado, codigo, mensagem);

    public static ErroDeDominio Conflito(string codigo, string mensagem) =>
        new(TipoDeErro.Conflito, codigo, mensagem);

    public static ErroDeDominio NaoAutorizado(string codigo, string mensagem) =>
        new(TipoDeErro.NaoAutorizado, codigo, mensagem);

    public static ErroDeDominio Indisponivel(string codigo, string mensagem) =>
        new(TipoDeErro.Indisponivel, codigo, mensagem);
}
