namespace Pedidos.Domain.Pedidos;

/// <summary>Os três status do pedido, na única ordem permitida: Pendente, Processando, Finalizado.</summary>
public enum StatusDoPedido
{
    Pendente = 1,
    Processando = 2,
    Finalizado = 3,
}
