using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Catalog.IntegrationEvents.EventHandlers;

public sealed class FeedbackCreatedIntegrationEventHandler(IBookRepository repository)
{
    [WolverineHandler]
    public async Task<BookUpdatedRatingFailedIntegrationEvent?> Handle(
        FeedbackCreatedIntegrationEvent @event,
        CancellationToken cancellationToken
    )
    {
        var book = await repository.GetByIdForUpdateAsync(
            @event.BookId,
            cancellationToken: cancellationToken
        );

        if (book is null)
        {
            return new BookUpdatedRatingFailedIntegrationEvent(@event.FeedbackId);
        }

        book.AddRating(@event.Rating);
        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        return null;
    }
}
