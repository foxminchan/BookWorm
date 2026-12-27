namespace BookWorm.Catalog.Features.Authors.Update;

internal sealed class UpdateAuthorEndpoint : IEndpoint<NoContent, UpdateAuthorCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                AuthorConstants.Route,
                async (
                    UpdateAuthorCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPut()
            .WithTags(AuthorConstants.Tag)
            .WithName(nameof(UpdateAuthorEndpoint))
            .WithSummary("Update Author")
            .WithDescription("Update an existing author in the catalog")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        UpdateAuthorCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
