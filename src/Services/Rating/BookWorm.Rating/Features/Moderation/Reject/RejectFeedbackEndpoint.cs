namespace BookWorm.Rating.Features.Moderation.Reject;

internal sealed class RejectFeedbackEndpoint : IEndpoint<NoContent, RejectFeedbackCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                FeedbackConstants.RejectRoute,
                async (
                    [AsParameters] RejectFeedbackCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithTags(FeedbackConstants.Tag)
            .WithName(nameof(RejectFeedbackEndpoint))
            .WithSummary("Reject Feedback")
            .WithDescription("Reject a review so it remains hidden from customers")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        RejectFeedbackCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
