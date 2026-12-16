using Pedidos.Domain.Comum;

namespace Pedidos.Api.Middlewares;

public static class ErrosDeOrigem
{
    public static readonly ErroDeDominio NaoPermitida =
        ErroDeDominio.NaoAutorizado("sessao.origem_nao_permitida", "Origem da requisição não permitida.");
}
