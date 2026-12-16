using Pedidos.Domain.Clientes;
using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes;

/// <summary>O cadastro de um cliente como os casos de uso o devolvem, na escrita e na leitura.</summary>
public sealed record ClienteCadastrado(ClienteId Id, NomeDoCliente Nome, Email? Email, DateTimeOffset CriadoEm)
{
    public static ClienteCadastrado De(Cliente cliente) =>
        new(cliente.Id, cliente.Nome, cliente.Email, cliente.CriadoEm);
}
