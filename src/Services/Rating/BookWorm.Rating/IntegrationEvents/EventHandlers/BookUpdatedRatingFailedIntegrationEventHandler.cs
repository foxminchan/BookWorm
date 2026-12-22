using BookWorm.Contracts;
using Wolverine.Attributes;

namespace BookWorm.Rating.IntegrationEvents.EventHandlers;

public sealed class BookUpdatedRatingFailedIntegrationEventHandler(IFeedbackRepository repository)
{
    [WolverineHandler]
    public async Task Handle(
        BookUpdatedRatingFailedIntegrationEvent @event,
        CancellationToken cancellationToken
    )
    {
        var feedback = await repository.GetByIdAsync(@event.FeedbackId, cancellationToken);

        if (feedback is null)
        {
            return;
        }

        feedback.Revert();

        repository.Delete(feedback);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
    }
}
