using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Clientes;

// A alteração troca o cadastro inteiro: sem o e-mail, o cliente fica sem e-mail.
public sealed record AlterarClienteRequest(
    [property: NomeValido] string? Nome,
    [property: EmailOpcionalValido] string? Email = null);
