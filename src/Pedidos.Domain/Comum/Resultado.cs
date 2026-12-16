using System.Diagnostics.CodeAnalysis;

namespace Pedidos.Domain.Comum;

/// <summary>
/// Desfecho de uma operação do domínio. Falha esperada volta como valor, e não como exceção,
/// para quem chama ser obrigado a tratar.
/// </summary>
public class Resultado
{
    protected Resultado(ErroDeDominio? erro) => Erro = erro;

    public ErroDeDominio? Erro { get; }

    [MemberNotNullWhen(false, nameof(Erro))]
    public bool Sucesso => Erro is null;

    [MemberNotNullWhen(true, nameof(Erro))]
    public bool Falhou => Erro is not null;

    public static Resultado Ok() => new(null);

    public static Resultado Falha(ErroDeDominio erro) => new(erro);

    public static Resultado<T> Ok<T>(T valor) => new(valor);

    public static Resultado<T> Falha<T>(ErroDeDominio erro) => new(erro);
}

public sealed class Resultado<T> : Resultado
{
    private readonly T? _valor;

    internal Resultado(T valor)
        : base(null) => _valor = valor;

    internal Resultado(ErroDeDominio erro)
        : base(erro)
    {
    }

    /// <summary>O valor de uma operação bem-sucedida. Ler o valor de uma falha é erro de programação.</summary>
    public T Valor => Sucesso && _valor is not null
        ? _valor
        : throw new InvalidOperationException($"Resultado em falha não tem valor: {Erro?.Codigo}.");

    public static implicit operator Resultado<T>(ErroDeDominio erro) => new(erro);
}
