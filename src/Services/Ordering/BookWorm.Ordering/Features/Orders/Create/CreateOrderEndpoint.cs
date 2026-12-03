using BookWorm.Ordering.Features.Orders.Get;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.Features.Orders.Create;

internal sealed class CreateOrderEndpoint : IEndpoint<Created<OrderId>, ISender, LinkGenerator>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                "/orders",
                async (
                    [FromHeader(Name = Http.RequestIdHeader)]
                    [Description("The idempotency key of the order to be created")]
                        string key,
                    ISender sender,
                    LinkGenerator linker,
                    CancellationToken cancellationToken
                ) => await HandleAsync(sender, linker, cancellationToken)
            )
            .ProducesPost<OrderId>(false)
            .WithIdempotency()
            .WithTags(nameof(Order))
            .WithName(nameof(CreateOrderEndpoint))
            .WithSummary("Create Order")
            .WithDescription("Create a new order")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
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
