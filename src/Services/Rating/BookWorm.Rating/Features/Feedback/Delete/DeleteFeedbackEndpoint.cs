namespace BookWorm.Rating.Features.Feedback.Delete;

internal sealed class DeleteFeedbackEndpoint : IEndpoint<NoContent, DeleteFeedbackCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                FeedbackConstants.ItemRoute,
                async (
                    [AsParameters] DeleteFeedbackCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(FeedbackConstants.Tag)
            .WithName(nameof(DeleteFeedbackEndpoint))
            .WithSummary("Delete Feedback")
            .WithDescription("Delete a feedback entry by its unique identifier")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Admin)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        DeleteFeedbackCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
