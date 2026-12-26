using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Catalog.IntegrationEvents.EventHandlers;

public sealed class FeedbackDeletedIntegrationEventHandler(IBookRepository repository)
{
    [WolverineHandler]
    [Deduplicated]
    public async Task Handle(
        FeedbackDeletedIntegrationEvent @event,
        CancellationToken cancellationToken
    )
    {
        var book = await repository.GetByIdForUpdateAsync(
            @event.BookId,
            cancellationToken: cancellationToken
        );

        if (book is null)
        {
            return;
        }

        book.RemoveRating(@event.Rating);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
    }
}
