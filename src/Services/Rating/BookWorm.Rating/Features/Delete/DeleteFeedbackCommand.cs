using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Rating.Features.Delete;

[Transactional]
public sealed record DeleteFeedbackCommand(FeedbackId Id, Guid? BookId = null) : ICommand;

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
