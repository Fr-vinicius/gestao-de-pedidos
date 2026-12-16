using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Clientes;

public sealed record CadastrarClienteRequest(
    [property: NomeValido] string? Nome,
    [property: EmailOpcionalValido] string? Email = null);
