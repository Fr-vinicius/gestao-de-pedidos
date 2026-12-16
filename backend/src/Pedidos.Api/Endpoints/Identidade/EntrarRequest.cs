using Pedidos.Api.Endpoints.Validacao;

namespace Pedidos.Api.Endpoints.Identidade;

// A senha do login só é obrigatória: conferir o tamanho aqui contaria a quem tenta qual é a regra.
public sealed record EntrarRequest(
    [property: EmailValido] string? Email,
    [property: Obrigatorio] string? Senha);
