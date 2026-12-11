using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.SharedKernel;

public interface IDomainEventDispatcher
{
    Task DispatchAndClearEvents(
        IReadOnlyList<IHasDomainEvents> entitiesWithEvents,
        CancellationToken cancellationToken = default
    );
}
