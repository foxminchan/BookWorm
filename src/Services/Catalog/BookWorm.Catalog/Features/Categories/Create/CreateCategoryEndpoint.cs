namespace BookWorm.Catalog.Features.Categories.Create;

internal sealed class CreateCategoryEndpoint
    : IEndpoint<Ok<CategoryId>, CreateCategoryCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                CategoryConstants.Route,
                async (
                    CreateCategoryCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPostWithoutLocation<CategoryId>()
            .WithTags(CategoryConstants.Tag)
            .WithName(nameof(CreateCategoryEndpoint))
            .WithSummary("Create Category")
            .WithDescription("Create a new category in the catalog system")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<CategoryId>> HandleAsync(
        CreateCategoryCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);

        return TypedResults.Ok(CategoryId.From(result));
    }
}
