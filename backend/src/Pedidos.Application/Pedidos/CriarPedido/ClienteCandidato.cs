using Pedidos.Domain.Clientes;

namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// Um dos clientes com o nome pedido, quando há mais de um. Vai na resposta do erro como está, para
/// quem chamou escolher o id.
/// </summary>
public sealed record ClienteCandidato(Guid Id, string Nome, string? Email, DateTimeOffset CriadoEm)
{
    public static ClienteCandidato De(Cliente cliente) =>
        new(cliente.Id.Valor, cliente.Nome.Valor, cliente.Email?.Endereco, cliente.CriadoEm);
}
