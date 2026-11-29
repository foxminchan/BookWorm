using System.Security.Claims;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Rating.Features.Create;

[Transactional]
public sealed record CreateFeedbackCommand(
    Guid BookId,
    [property: PIIData] string? FirstName,
    [property: PIIData] string? LastName,
    string? Comment,
    int Rating
) : ICommand<FeedbackId>;

internal sealed class CreateFeedbackHandler(
    IFeedbackRepository repository,
    ClaimsPrincipal? claimsPrincipal = null
) : ICommandHandler<CreateFeedbackCommand, FeedbackId>
{
    public async ValueTask<FeedbackId> Handle(
        CreateFeedbackCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = Guard.Against.NotAuthenticated(
            claimsPrincipal?.FindFirstValue(ClaimTypes.NameIdentifier)
        );

        var result = await repository.AddAsync(
            new(
                request.BookId,
                request.FirstName,
                request.LastName,
                request.Comment,
                request.Rating,
                userId
            ),
            cancellationToken
        );

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return result.Id;
    }
}
