using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Rating.Features.Feedback.Delete;

internal sealed record DeleteFeedbackCommand(
    [property: Description("The unique identifier of the feedback to be deleted")] FeedbackId Id,
    [property: Description("Optional book identifier partition key to scope the lookup")]
        Guid? BookId = null
) : ICommand;

internal sealed class DeleteFeedbackHandler(IFeedbackRepository repository)
    : ICommandHandler<DeleteFeedbackCommand>
{
    public async ValueTask<Unit> Handle(
        DeleteFeedbackCommand request,
        CancellationToken cancellationToken
    )
    {
        var feedback = request.BookId.HasValue
            ? await repository.GetByIdAsync(
                (Guid)request.Id,
                request.BookId.Value,
                cancellationToken
            )
            : await repository.GetByIdAsync((Guid)request.Id, cancellationToken);

        Guard.Against.NotFound(feedback, (Guid)request.Id);

        feedback.Remove();

        repository.Delete(feedback);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
