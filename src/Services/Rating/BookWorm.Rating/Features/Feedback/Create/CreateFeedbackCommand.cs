using System.Security.Claims;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Rating.Extensions;

namespace BookWorm.Rating.Features.Feedback.Create;

internal sealed record CreateFeedbackCommand(
    Guid BookId,
    [property: PIIData] string? FirstName,
    [property: PIIData] string? LastName,
    string? Comment,
    int Rating
) : ICommand<FeedbackId>;

internal sealed class CreateFeedbackHandler(
    IFeedbackRepository repository,
    IVerifiedPurchaseRepository verifiedPurchaseRepository,
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<CreateFeedbackCommand, FeedbackId>
{
    public async ValueTask<FeedbackId> Handle(
        CreateFeedbackCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetUserId().ToUserId();
        var bookId = BookId.From(request.BookId);
        var isVerifiedPurchase = await verifiedPurchaseRepository.ExistsAsync(
            bookId,
            userId,
            cancellationToken
        );

        var feedback = string.IsNullOrWhiteSpace(request.Comment)
            ? new Domain.FeedbackAggregator.Feedback(
                bookId,
                request.FirstName,
                request.LastName,
                request.Comment,
                request.Rating,
                userId,
                isVerifiedPurchase
            )
            : Domain.FeedbackAggregator.Feedback.CreatePending(
                bookId,
                request.FirstName,
                request.LastName,
                request.Comment,
                request.Rating,
                userId,
                isVerifiedPurchase
            );

        var result = await repository.AddAsync(feedback, cancellationToken);

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return result.Id;
    }
}
