using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.CriarPedido;

public static class ErrosDeCriarPedido
{
    public static readonly ErroDeDominio ClienteNaoInformado = ErroDeDominio.Validacao(
        "pedido.cliente_nao_informado",
        "Cliente não informado. Enviar cliente ou cliente_id.");

    public static readonly ErroDeDominio ClienteEmDuasFormas = ErroDeDominio.Validacao(
        "pedido.cliente_em_duas_formas",
        "Cliente informado de duas formas. Enviar só cliente ou só cliente_id.");

    public static readonly ErroDeDominio ProdutoNaoInformado = ErroDeDominio.Validacao(
        "pedido.produto_nao_informado",
        "Produto não informado. Enviar produto ou produto_id.");

    public static readonly ErroDeDominio ProdutoEmDuasFormas = ErroDeDominio.Validacao(
        "pedido.produto_em_duas_formas",
        "Produto informado de duas formas. Enviar só produto ou só produto_id.");
}
