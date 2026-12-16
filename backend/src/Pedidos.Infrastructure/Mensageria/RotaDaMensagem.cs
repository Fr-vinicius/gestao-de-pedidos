namespace Pedidos.Infrastructure.Mensageria;

/// <summary>
/// Para onde vai um tipo de mensagem na exchange de pedidos. Mensagem obrigatória que não chega a
/// nenhuma fila é recusada pelo broker e continua pendente no outbox.
/// </summary>
public sealed record RotaDaMensagem(string ChaveDeRoteamento, bool Obrigatoria);
