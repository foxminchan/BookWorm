namespace BookWorm.Rating.Features.Delete;

internal sealed class DeleteFeedbackEndpoint : IEndpoint<NoContent, FeedbackId, Guid?, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                FeedbackConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the feedback to be deleted")]
                        FeedbackId id,
                    [Description("Optional book identifier partition key to scope the lookup")]
                        Guid? bookId,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, bookId, sender, cancellationToken)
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
        FeedbackId id,
        Guid? bookId,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteFeedbackCommand(id, bookId), cancellationToken);

        return TypedResults.NoContent();
    }
}
