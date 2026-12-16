using Pedidos.Domain.Comum;

namespace Pedidos.Domain.Clientes;

public static class ErrosDeCliente
{
    public static readonly ErroDeDominio NaoEncontrado =
        ErroDeDominio.NaoEncontrado("cliente.nao_encontrado", "Cliente não encontrado.");

    public static readonly ErroDeDominio ComPedidos =
        ErroDeDominio.Conflito("cliente.com_pedidos", "Cliente com pedidos não pode ser excluído.");
}
