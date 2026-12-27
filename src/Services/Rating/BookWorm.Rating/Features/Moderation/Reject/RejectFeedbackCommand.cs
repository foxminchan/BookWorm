using BookWorm.Chassis.Utilities.Guards;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Rating.Features.Moderation.Reject;

internal sealed record RejectFeedbackRequest(string? Reason = null);

internal sealed record RejectFeedbackCommand(
    [property: Description("The unique identifier of the feedback to reject")] FeedbackId Id,
    [property: Description("Optional book identifier partition key to scope the lookup")]
        Guid? BookId = null,
    [property: FromBody] RejectFeedbackRequest? Body = null
) : ICommand;

internal sealed class RejectFeedbackHandler(IFeedbackRepository repository)
    : ICommandHandler<RejectFeedbackCommand>
{
    public async ValueTask<Unit> Handle(
        RejectFeedbackCommand request,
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

        feedback.RejectModeration(request.Body?.Reason);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return Unit.Value;
    }
}
