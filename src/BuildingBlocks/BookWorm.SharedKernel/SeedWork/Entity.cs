namespace BookWorm.SharedKernel.SeedWork;

public abstract class Entity : HasDomainEvents
{
    public Guid Id { get; init; }
}

public abstract class Entity<TId> : Entity
    where TId : IEquatable<TId>
{
    public new TId Id { get; init; } = default!;
}
