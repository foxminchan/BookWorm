namespace BookWorm.Rating.Features.Create;

internal sealed class CreateFeedbackEndpoint
    : IEndpoint<Ok<FeedbackId>, CreateFeedbackCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                string.Empty,
                async (
                    CreateFeedbackCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPostWithoutLocation<FeedbackId>()
            .WithTags(nameof(Feedback))
            .WithName(nameof(CreateFeedbackEndpoint))
            .WithSummary("Create Feedback")
            .WithDescription("Create a new feedback")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<FeedbackId>> HandleAsync(
        CreateFeedbackCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);

        return TypedResults.Ok(result);
    }
}
