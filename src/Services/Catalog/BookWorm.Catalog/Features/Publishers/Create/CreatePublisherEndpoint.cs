namespace BookWorm.Catalog.Features.Publishers.Create;

internal sealed class CreatePublisherEndpoint
    : IEndpoint<Ok<PublisherId>, CreatePublisherCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                PublisherConstants.Route,
                async (
                    CreatePublisherCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPostWithoutLocation<PublisherId>()
            .WithTags(PublisherConstants.Tag)
            .WithName(nameof(CreatePublisherEndpoint))
            .WithSummary("Create Publisher")
            .WithDescription("Create a new publisher in the catalog")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<PublisherId>> HandleAsync(
        CreatePublisherCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);

        return TypedResults.Ok(PublisherId.From(result));
    }
}
