namespace BookWorm.Catalog.Features.Categories.List;

internal sealed class ListCategoriesEndpoint : IEndpoint<Ok<IReadOnlyList<CategoryDto>>, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/categories", async (ISender sender, CancellationToken cancellationToken) =>
                await HandleAsync(sender, cancellationToken)
            )
            .ProducesGet<IReadOnlyList<CategoryDto>>()
            .WithTags(nameof(Category))
            .WithName(nameof(ListCategoriesEndpoint))
            .WithSummary("List Categories")
            .WithDescription("List all categories")
            .MapToApiVersion(ApiVersions.V1)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<IReadOnlyList<CategoryDto>>> HandleAsync(
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(new ListCategoriesQuery(), cancellationToken);

        return TypedResults.Ok(result);
    }
}
