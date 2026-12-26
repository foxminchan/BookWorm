namespace BookWorm.Catalog.Features.Authors.Create;

internal sealed class CreateAuthorEndpoint : IEndpoint<Ok<AuthorId>, CreateAuthorCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                AuthorConstants.Route,
                async (
                    CreateAuthorCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .ProducesPostWithoutLocation<AuthorId>()
            .WithTags(AuthorConstants.Tag)
            .WithName(nameof(CreateAuthorEndpoint))
            .WithSummary("Create Author")
            .WithDescription("Create a new author in the catalog system")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<Ok<AuthorId>> HandleAsync(
        CreateAuthorCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);

        return TypedResults.Ok(result);
    }
}
