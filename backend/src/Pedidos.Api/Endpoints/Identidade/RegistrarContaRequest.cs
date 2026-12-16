using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Identidade;

public sealed record RegistrarContaRequest(
    [property: NomeValido] string? NomeDaConta,
    [property: NomeValido] string? Nome,
    [property: EmailValido] string? Email,
    [property: SenhaValida] string? Senha);
