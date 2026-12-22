using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.SharedKernel;

public interface IDomainEventDispatcher
{
    /// <summary>
    ///     Dispatches all pending domain events from the specified entities and clears them.
    /// </summary>
    /// <param name="entitiesWithEvents">The entities whose domain events should be dispatched.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous dispatch operation.</returns>
    Task DispatchAndClearEvents(
        IReadOnlyList<IHasDomainEvents> entitiesWithEvents,
        CancellationToken cancellationToken = default
    );
}
