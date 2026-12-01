using System.Security.Claims;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.Security.Extensions;
using BookWorm.Rating.Extensions;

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
    ClaimsPrincipal claimsPrincipal
) : ICommandHandler<CreateFeedbackCommand, FeedbackId>
{
    public async ValueTask<FeedbackId> Handle(
        CreateFeedbackCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal[ClaimTypes.NameIdentifier].ToUserId();

        var result = await repository.AddAsync(
            new(
                BookId.From(request.BookId),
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
