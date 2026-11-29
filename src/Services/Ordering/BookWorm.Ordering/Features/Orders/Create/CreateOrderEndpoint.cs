using BookWorm.Ordering.Features.Orders.Get;

namespace BookWorm.Ordering.Features.Orders.Create;

internal sealed class CreateOrderEndpoint : IEndpoint<Created<OrderId>, ISender, LinkGenerator>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", async (ISender sender, LinkGenerator linker) =>
                await HandleAsync(sender, linker)
            )
            .ProducesPost<OrderId>(false)
            .WithIdempotency("The idempotency key of the order to be created")
            .WithTags(nameof(Order))
            .WithName(nameof(CreateOrderEndpoint))
            .WithSummary("Create Order")
            .WithDescription("Create a new order")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<Created<OrderId>> HandleAsync(
        ISender request,
        LinkGenerator linker,
        CancellationToken cancellationToken = default
    )
    {
        var result = await request.Send(new CreateOrderCommand(), cancellationToken);

        var path = linker.GetPathByName(nameof(GetOrderEndpoint), new { id = result });

        return TypedResults.Created(path, result);
    }
}
