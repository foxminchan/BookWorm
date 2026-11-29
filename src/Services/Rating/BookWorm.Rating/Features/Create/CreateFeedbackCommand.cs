using System.Security.Claims;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Logging;
using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Rating.Domain.Exceptions;
using Microsoft.Identity.Web;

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
        var userId = Guard.Against.NotAuthenticated(
            claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier)
        );

        var existingId = Feedback.CreateDeterministicFeedbackId(request.BookId, userId);
        if (await repository.GetByIdAsync(existingId, cancellationToken) is not null)
        {
            throw new RatingDomainException(
                $"User has already submitted feedback for book '{request.BookId}'."
            );
        }

        var (firstName, lastName) = ResolveReviewerName(claimsPrincipal, request);

        var result = await repository.AddAsync(
            new(request.BookId, firstName, lastName, request.Comment, request.Rating, userId),
            cancellationToken
        );

        await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

        return result.Id;
    }

    private static (string? FirstName, string? LastName) ResolveReviewerName(
        ClaimsPrincipal principal,
        CreateFeedbackCommand request
    )
    {
        var claimFirstName = principal.FindFirstValue(ClaimTypes.GivenName)
            ?? principal.FindFirstValue("given_name");
        var claimLastName = principal.FindFirstValue(ClaimTypes.Surname)
            ?? principal.FindFirstValue("family_name");

        if (string.IsNullOrWhiteSpace(claimFirstName) && string.IsNullOrWhiteSpace(claimLastName))
        {
            var fullName = principal.FindFirstValue(ClaimConstants.Name)
                ?? principal.FindFirstValue(ClaimTypes.Name);

            if (!string.IsNullOrWhiteSpace(fullName))
            {
                var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                claimFirstName = parts[0];
                claimLastName = parts.Length > 1 ? parts[1] : null;
            }
        }

        var firstName = string.IsNullOrWhiteSpace(claimFirstName)
            ? request.FirstName
            : claimFirstName.Trim();
        var lastName = string.IsNullOrWhiteSpace(claimLastName)
            ? request.LastName
            : claimLastName.Trim();

        return (firstName, lastName);
    }
}
