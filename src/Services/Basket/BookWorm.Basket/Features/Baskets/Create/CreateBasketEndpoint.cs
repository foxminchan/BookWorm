using BookWorm.Basket.Features.Baskets.Get;

namespace BookWorm.Basket.Features.Baskets.Create;

internal sealed class CreateBasketEndpoint
    : IEndpoint<Created<CustomerId>, CreateBasketCommand, ISender, LinkGenerator>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                BasketConstants.Route,
                async (
                    CreateBasketCommand command,
                    ISender sender,
                    LinkGenerator linker,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, linker, cancellationToken)
            )
            .ProducesPost<CustomerId>()
            .WithTags(BasketConstants.Tag)
            .WithName(nameof(CreateBasketEndpoint))
            .WithSummary("Create Basket")
            .WithDescription("Create a new basket for the current user")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Created<CustomerId>> HandleAsync(
        CreateBasketCommand command,
        ISender sender,
        LinkGenerator linker,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);

        var path = linker.GetPathByName(nameof(GetBasketEndpoint));

        return TypedResults.Created(path, result);
    }
}
