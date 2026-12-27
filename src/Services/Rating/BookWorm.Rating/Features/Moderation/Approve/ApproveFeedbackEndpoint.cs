namespace BookWorm.Rating.Features.Moderation.Approve;

internal sealed class ApproveFeedbackEndpoint
    : IEndpoint<NoContent, ApproveFeedbackCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                FeedbackConstants.ApproveRoute,
                async (
                    [AsParameters] ApproveFeedbackCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .WithTags(FeedbackConstants.Tag)
            .WithName(nameof(ApproveFeedbackEndpoint))
            .WithSummary("Approve Feedback")
            .WithDescription("Approve a flagged or pending review so it is published")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        ApproveFeedbackCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
