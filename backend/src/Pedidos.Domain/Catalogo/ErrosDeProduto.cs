using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Catalogo;

public static class ErrosDeProduto
{
    public static readonly ErroDeDominio NaoEncontrado =
        ErroDeDominio.NaoEncontrado("produto.nao_encontrado", "Produto não encontrado.");

    public static readonly ErroDeDominio ComPedidos =
        ErroDeDominio.Conflito("produto.com_pedidos", "Produto com pedidos não pode ser excluído.");
}
