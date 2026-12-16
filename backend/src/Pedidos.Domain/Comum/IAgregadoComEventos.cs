namespace Pedidos.Domain.Comum;

/// <summary>
/// O que todo agregado oferece a quem grava: os eventos que registrou e a forma de limpá-los depois
/// de recolhidos. Existe para a gravação recolher os eventos de qualquer agregado, sem conhecer cada
/// um pelo nome.
/// </summary>
public interface IAgregadoComEventos
{
    IReadOnlyList<EventoDeDominio> Eventos { get; }

    void LimparEventos();
}
