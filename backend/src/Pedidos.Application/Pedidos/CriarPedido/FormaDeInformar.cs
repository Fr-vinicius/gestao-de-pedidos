using Pedidos.Domain.Comum;

namespace Pedidos.Application.Pedidos.CriarPedido;

/// <summary>
/// Cliente e produto chegam ao pedido em texto ou por id, e cada um por exatamente uma das formas.
/// Com as duas, o pedido poderia gravar o nome de um cadastro com o id de outro: nenhuma é escolhida em
/// silêncio. A borda confere com a mesma regra, para apontar o campo.
/// </summary>
public static class FormaDeInformar
{
    public static Resultado Cliente(string? texto, Guid? id) =>
        Conferir(texto, id, ErrosDeCriarPedido.ClienteNaoInformado, ErrosDeCriarPedido.ClienteEmDuasFormas);

    public static Resultado Produto(string? texto, Guid? id) =>
        Conferir(texto, id, ErrosDeCriarPedido.ProdutoNaoInformado, ErrosDeCriarPedido.ProdutoEmDuasFormas);

    private static Resultado Conferir(string? texto, Guid? id, ErroDeDominio naoInformado, ErroDeDominio emDuasFormas) =>
        (texto, id) switch
        {
            (null, null) => Resultado.Falha(naoInformado),
            (not null, not null) => Resultado.Falha(emDuasFormas),
            _ => Resultado.Ok(),
        };
}
