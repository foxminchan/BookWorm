namespace BookWorm.Catalog.Features.Categories.Delete;

internal sealed class DeleteCategoryEndpoint : IEndpoint<NoContent, CategoryId, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(
                CategoryConstants.ItemRoute,
                async (
                    [Description("The unique identifier of the category to be deleted")]
                        CategoryId id,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(id, sender, cancellationToken)
            )
            .ProducesDelete()
            .WithTags(CategoryConstants.Tag)
            .WithName(nameof(DeleteCategoryEndpoint))
            .WithSummary("Delete Category")
            .WithDescription("Delete a category from the catalog system")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        CategoryId id,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(new DeleteCategoryCommand((Guid)id), cancellationToken);

        return TypedResults.NoContent();
    }
}
