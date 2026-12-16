using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Pedidos;

public static class ErrosDePedido
{
    public const string CodigoDeTransicaoInvalida = "pedido.transicao_invalida";

    public static ErroDeDominio TransicaoInvalida(StatusDoPedido atual, StatusDoPedido pedido) =>
        ErroDeDominio.RegraDeNegocio(CodigoDeTransicaoInvalida, $"Pedido em {atual} não pode ir para {pedido}.");
}
