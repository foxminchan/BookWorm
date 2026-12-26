namespace BookWorm.Catalog.Features.Authors.Delete;

internal sealed class DeleteAuthorEndpoint : IEndpoint<NoContent, AuthorId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                AuthorConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the author to be deleted")] AuthorId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(AuthorConstants.Tag)
            .WithName(nameof(DeleteAuthorEndpoint))
            .WithSummary("Delete Author")
            .WithDescription("Delete an author from the catalog system")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        AuthorId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteAuthorCommand(id), cancellationToken);

        return TypedResults.NoContent();
    }
}
