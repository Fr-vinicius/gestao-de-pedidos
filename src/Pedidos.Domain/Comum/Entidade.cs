namespace Pedidos.Domain.Comum;

/// <summary>Objeto com identidade: dois são o mesmo quando têm o mesmo id, quaisquer que sejam os outros dados.</summary>
public abstract class Entidade<TId> : IEquatable<Entidade<TId>>
    where TId : struct, IEquatable<TId>
{
    protected Entidade(TId id) => Id = id;

    public TId Id { get; }

    public bool Equals(Entidade<TId>? outra) =>
        outra is not null && outra.GetType() == GetType() && outra.Id.Equals(Id);

    public override bool Equals(object? obj) => Equals(obj as Entidade<TId>);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
