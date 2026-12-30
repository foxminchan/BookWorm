using BookWorm.Ordering.Features.Orders.Get;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Ordering.Features.Orders.Create;

internal sealed class CreateOrderEndpoint
    : IEndpoint<
        Results<
            Created<OrderId>,
            UnprocessableEntity<ProblemDetails>,
            NotFound<ProblemDetails>,
            Conflict<ProblemDetails>
        >,
        ISender,
        LinkGenerator
    >
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                OrderConstants.Route,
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
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .WithIdempotency()
            .WithTags(OrderConstants.Tag)
            .WithName(nameof(CreateOrderEndpoint))
            .WithSummary("Create Order")
            .WithDescription(
                "Create a new order from the current user's basket with idempotency support"
            )
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization()
            .RequireAuthorization(Authorization.Policies.Write)
            .RequirePerUserRateLimit();
    }

    public async Task<
        Results<
            Created<OrderId>,
            UnprocessableEntity<ProblemDetails>,
            NotFound<ProblemDetails>,
            Conflict<ProblemDetails>
        >
    > HandleAsync(
        ISender request,
        LinkGenerator linker,
        CancellationToken cancellationToken = default
    )
    {
        var result = await request.Send(new CreateOrderCommand(), cancellationToken);

        return result switch
        {
            CreateOrderResult.Success success => TypedResults.Created(
                linker.GetPathByName(nameof(GetOrderEndpoint), new { id = success.OrderId }),
                success.OrderId
            ),
            CreateOrderResult.EmptyBasketError error => TypedResults.UnprocessableEntity(
                new ProblemDetails
                {
                    Title = "Cannot create order.",
                    Detail = error.Message,
                    Status = StatusCodes.Status422UnprocessableEntity,
                }
            ),
            CreateOrderResult.BuyerNotFoundError error => TypedResults.NotFound(
                new ProblemDetails
                {
                    Title = "Buyer not found.",
                    Detail = $"Buyer with id {error.BuyerId} not found.",
                    Status = StatusCodes.Status404NotFound,
                }
            ),
            CreateOrderResult.BookNotFoundError error => TypedResults.NotFound(
                new ProblemDetails
                {
                    Title = "Book not found.",
                    Detail = $"Book with id {error.BookId} not found.",
                    Status = StatusCodes.Status404NotFound,
                }
            ),
            CreateOrderResult.BookUnavailableError error => TypedResults.Conflict(
                new ProblemDetails
                {
                    Title = "Book is not available for purchase.",
                    Detail =
                        $"Book '{error.BookId}' is not available for purchase (status: {error.Status}).",
                    Status = StatusCodes.Status409Conflict,
                }
            ),
        };
    }
}
