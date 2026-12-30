using BookWorm.Catalog.Grpc.Services;

namespace BookWorm.Ordering.Features.Orders.Create;

public closed record CreateOrderResult
{
    public sealed record Success(OrderId OrderId) : CreateOrderResult;

    public sealed record EmptyBasketError(string Message) : CreateOrderResult;

    public sealed record BuyerNotFoundError(string BuyerId) : CreateOrderResult;

    public sealed record BookNotFoundError(string BookId) : CreateOrderResult;

    public sealed record BookUnavailableError(string BookId, BookStatus Status) : CreateOrderResult;
}
