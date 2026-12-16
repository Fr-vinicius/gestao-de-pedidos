using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

public static class ErrosDeRefreshToken
{
    public static readonly ErroDeDominio Inativo =
        ErroDeDominio.NaoAutorizado("refresh_token.inativo", "Sessão expirada. Entrar novamente para continuar.");
}
