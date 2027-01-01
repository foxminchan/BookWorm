using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Chassis.EventBus.Dispatcher;

public interface IEventDispatcher
{
    /// <summary>
    ///     Dispatches a domain event to its registered handlers.
    /// </summary>
    /// <param name="event">The domain event to dispatch.</param>
    /// <param name="cancellationToken">Cancels the dispatch.</param>
    Task DispatchAsync(DomainEvent @event, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Dispatches a domain event and attaches <paramref name="userId" /> to the publishing
    ///     context headers so async consumers (Marten projections, background daemons) keep the
    ///     originating user after <c>HttpContext</c> is gone.
    /// </summary>
    /// <param name="event">The domain event to dispatch.</param>
    /// <param name="userId">
    ///     User ID to attach to integration event headers. When <see langword="null" /> or empty,
    ///     behaves like <see cref="DispatchAsync(DomainEvent, CancellationToken)" />.
    /// </param>
    /// <param name="cancellationToken">Cancels the dispatch.</param>
    Task DispatchAsync(
        DomainEvent @event,
        string? userId,
        CancellationToken cancellationToken = default
    );
}
