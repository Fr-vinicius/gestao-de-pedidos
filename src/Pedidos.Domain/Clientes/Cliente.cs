using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Clientes;

/// <summary>Quem compra. Cadastrado por uma conta e visível só para ela. O e-mail é opcional.</summary>
public sealed class Cliente : RaizDeAgregado<ClienteId>
{
    private Cliente(ClienteId id, ContaId contaId, NomeDoCliente nome, Email? email, DateTimeOffset criadoEm)
        : base(id)
    {
        ContaId = contaId;
        Nome = nome;
        Email = email;
        CriadoEm = criadoEm;
    }

    public ContaId ContaId { get; }

    public NomeDoCliente Nome { get; private set; }

    public Email? Email { get; private set; }

    public DateTimeOffset CriadoEm { get; }

    public static Cliente Cadastrar(
        ClienteId id,
        ContaId contaId,
        NomeDoCliente nome,
        Email? email,
        DateTimeOffset agora) =>
        new(id, contaId, nome, email, agora);

    public void Alterar(NomeDoCliente nome, Email? email)
    {
        Nome = nome;
        Email = email;
    }
}
