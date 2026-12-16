using Pedidos.Application.Clientes;

namespace Pedidos.Api.Endpoints.Clientes;

public sealed record ClienteResponse(Guid Id, string Nome, string? Email, DateTimeOffset CriadoEm)
{
    public static ClienteResponse De(ClienteCadastrado cliente) =>
        new(cliente.Id.Valor, cliente.Nome.Valor, cliente.Email?.Endereco, cliente.CriadoEm);
}
