using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Rating.Features.Moderation.Approve;

internal sealed record ApproveFeedbackCommand(
    [property: Description("The unique identifier of the feedback to approve")] FeedbackId Id,
    [property: Description("Optional book identifier partition key to scope the lookup")]
        Guid? BookId = null
) : ICommand;

internal sealed class ApproveFeedbackHandler(IFeedbackRepository repository)
    : ICommandHandler<ApproveFeedbackCommand>
{
    public async ValueTask<Unit> Handle(
        ApproveFeedbackCommand request,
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

        feedback.ApproveModeration();

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
