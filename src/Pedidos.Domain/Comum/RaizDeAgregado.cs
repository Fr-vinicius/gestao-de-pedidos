namespace Pedidos.Domain.Comum;

/// <summary>
/// Porta de entrada de um agregado. Guarda os eventos de domínio até a gravação, quando são recolhidos
/// e viram mensagens do outbox na mesma transação.
/// </summary>
public abstract class RaizDeAgregado<TId> : Entidade<TId>, IAgregadoComEventos
    where TId : struct, IEquatable<TId>
{
    private readonly List<EventoDeDominio> _eventos = [];

    protected RaizDeAgregado(TId id)
        : base(id)
    {
    }

    public IReadOnlyList<EventoDeDominio> Eventos => _eventos;

    public void LimparEventos() => _eventos.Clear();

    protected void Registrar(EventoDeDominio evento) => _eventos.Add(evento);
}
