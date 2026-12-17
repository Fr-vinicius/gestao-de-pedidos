namespace Pedidos.Domain.Comum;

/// <summary>
/// Falha esperada de uma operação. O tipo decide o tratamento, o código é estável e serve a quem
/// consome a API, e a mensagem é a que a pessoa lê.
/// </summary>
public sealed record ErroDeDominio(TipoDeErro Tipo, string Codigo, string Mensagem)
{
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
