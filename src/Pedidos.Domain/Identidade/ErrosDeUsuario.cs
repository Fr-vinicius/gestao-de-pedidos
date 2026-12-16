using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Identidade;

public static class ErrosDeUsuario
{
    public static readonly ErroDeDominio SenhaSemHash =
        ErroDeDominio.Validacao("usuario.senha_sem_hash", "Usuário precisa de uma senha com hash.");
}
