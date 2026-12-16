using Pedidos.Domain.Comum;

namespace Pedidos.Application.Clientes.AlterarCliente;

public sealed record AlterarClienteComando(ClienteId Id, string? Nome, string? Email);
