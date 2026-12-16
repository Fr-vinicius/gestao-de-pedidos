using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

/// <summary>
/// Quem entra no sistema. Pertence a uma conta. Guarda só o hash da senha e controla o bloqueio
/// por tentativas erradas.
/// </summary>
public sealed class Usuario : RaizDeAgregado<UsuarioId>
{
    public const int MaximoDeTentativas = 5;

    public static readonly TimeSpan DuracaoDoBloqueio = TimeSpan.FromMinutes(15);

    private Usuario(
        UsuarioId id,
        ContaId contaId,
        string nome,
        Email email,
        string senhaHash,
        DateTimeOffset criadoEm)
        : base(id)
    {
        ContaId = contaId;
        Nome = nome;
        Email = email;
        SenhaHash = senhaHash;
        CriadoEm = criadoEm;
    }

    public ContaId ContaId { get; }

    public string Nome { get; }

    public Email Email { get; }

    public string SenhaHash { get; }

    public int TentativasFalhas { get; private set; }

    public DateTimeOffset? BloqueadoAte { get; private set; }

    public DateTimeOffset CriadoEm { get; }

    public static Resultado<Usuario> Criar(
        UsuarioId id,
        ContaId contaId,
        string? nome,
        Email email,
        string senhaHash,
        DateTimeOffset agora)
    {
        if (string.IsNullOrWhiteSpace(senhaHash))
        {
            return ErrosDeUsuario.SenhaSemHash;
        }

        var texto = TextoDeNome.Validar(nome);
        return texto.Falhou
            ? texto.Erro
            : Resultado.Ok(new Usuario(id, contaId, texto.Valor, email, senhaHash, agora));
    }

    public bool EstaBloqueado(DateTimeOffset agora) => BloqueadoAte is { } ate && agora < ate;

    /// <summary>
    /// Conta uma senha errada. Na quinta, bloqueia por 15 minutos. Tentativa feita durante o bloqueio
    /// não conta nem estende o prazo, para ninguém manter a conta bloqueada de propósito.
    /// </summary>
    public void RegistrarTentativaFalha(DateTimeOffset agora)
    {
        if (EstaBloqueado(agora))
        {
            return;
        }

        if (BloqueadoAte is not null)
        {
            // O bloqueio anterior venceu: a contagem recomeça.
            TentativasFalhas = 0;
            BloqueadoAte = null;
        }

        TentativasFalhas++;

        if (TentativasFalhas >= MaximoDeTentativas)
        {
            BloqueadoAte = agora + DuracaoDoBloqueio;
        }
    }

    public void RegistrarLoginBemSucedido()
    {
        TentativasFalhas = 0;
        BloqueadoAte = null;
    }
}
