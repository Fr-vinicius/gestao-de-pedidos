using Pedidos.Domain.Comum;

namespace Pedidos.Application.Comum;

public static class ErrosDeSessao
{
    public static readonly ErroDeDominio Invalida =
        ErroDeDominio.NaoAutorizado("sessao.invalida", "Sessão inválida. Entrar novamente para continuar.");
}
