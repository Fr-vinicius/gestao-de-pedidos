using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

/// <summary>Dona dos dados. Clientes, produtos e pedidos pertencem sempre a uma conta.</summary>
public sealed class Conta : RaizDeAgregado<ContaId>
{
    private Conta(ContaId id, string nome, DateTimeOffset criadaEm)
        : base(id)
    {
        Nome = nome;
        CriadaEm = criadaEm;
    }

    public string Nome { get; }

    public DateTimeOffset CriadaEm { get; }

    public static Resultado<Conta> Criar(ContaId id, string? nome, DateTimeOffset agora)
    {
        var texto = TextoDeNome.Validar(nome);
        return texto.Falhou ? texto.Erro : Resultado.Ok(new Conta(id, texto.Valor, agora));
    }
}
