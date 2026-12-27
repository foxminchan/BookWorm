namespace BookWorm.Rating.Features.Feedback.Summarize;

internal sealed class SummarizeFeedbackEndpoint : IEndpoint<Ok<SummarizeResult>, BookId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                FeedbackConstants.SummarizeRoute,
                async (
                    [Description("The unique identifier of the book to be summarized")] BookId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesGet<SummarizeResult>(hasNotFound: true)
            .WithTags(FeedbackConstants.Tag)
            .WithName(nameof(SummarizeFeedbackEndpoint))
            .WithSummary("Summarize Feedback")
            .WithDescription("Summarize feedback for a book by its unique identifier")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Read)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<SummarizeResult>> HandleAsync(
        BookId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new SummarizeFeedbackQuery((Guid)id), cancellationToken);

        return TypedResults.Ok(result);
    }
}
