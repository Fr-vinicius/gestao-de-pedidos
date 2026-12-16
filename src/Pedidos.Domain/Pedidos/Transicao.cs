namespace Pedidos.Domain.Pedidos;

/// <summary>O que aconteceu quando se pediu uma mudança de status.</summary>
public enum Transicao
{
    /// <summary>O status mudou, e o pedido registrou a linha do histórico e o evento.</summary>
    Aplicada,

    /// <summary>
    /// O pedido já estava no status pedido. Nada mudou: é o que torna seguro processar a mesma
    /// mensagem duas vezes.
    /// </summary>
    JaEstavaNesteStatus,
}
