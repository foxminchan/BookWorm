using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Ordering.Extensions;
using Microsoft.Extensions.Caching.Distributed;
using ZiggyCreatures.Caching.Fusion.Locking.Distributed;

namespace BookWorm.Ordering.Features.Orders.Create;

[Transactional]
public sealed record CreateOrderCommand : ICommand<OrderId>;

internal sealed class CreateOrderHandler(
    IOrderRepository repository,
    ClaimsPrincipal claimsPrincipal,
    IFusionCacheDistributedLocker distributedLocker,
    ILogger<CreateOrderHandler> logger,
    IBasketService basketService,
    IBookService bookService,
    IDistributedCache distributedCache
) : ICommandHandler<CreateOrderCommand, OrderId>
{
    private const string CacheName = "ordering";

    public async ValueTask<OrderId> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal[ClaimTypes.NameIdentifier].ToBuyerId();

        var userIdStr = userId.ToString();
        var lockName = $"order-create:{userIdStr}";
        var pendingCheckoutKey = PendingCheckoutKey(userIdStr);

        var locker = await distributedLocker.AcquireLockAsync(
            CacheName,
            string.Empty,
            string.Empty,
            userIdStr,
            lockName,
            TimeSpan.FromMinutes(1),
            logger,
            cancellationToken
        ) ?? throw new InvalidOperationException("Other process is already creating an order");

        try
        {
            var pendingCheckout = await distributedCache.GetAsync(
                pendingCheckoutKey,
                cancellationToken
            );

            if (pendingCheckout is { Length: > 0 })
            {
                throw new InvalidOperationException(
                    "A previous checkout is still being processed."
                );
            }

            var basketItems = await basketService.GetBasket(cancellationToken);

            Guard.Against.EmptyBasket(basketItems.Items);

            var response = await bookService.GetBooksByIdsAsync(
                basketItems.Items.Select(item => item.Id),
                cancellationToken
            );

            var booksById = response?.Books.ToDictionary(b => b.Id) ?? [];

            List<OrderItem> orderItems =
            [
                .. basketItems.Items.Select(item =>
                {
                    booksById.TryGetValue(item.Id, out var book);

                    Guard.Against.NotFound(book, item.Id);
                    Guard.Against.OutOfStock(book);

                    var bookPrice = Guard.Against.InvalidBookPrice(
                        book.PriceSale ?? book.Price,
                        book.Id
                    );

                    return new OrderItem(Guid.Parse(book.Id), item.Quantity, bookPrice);
                }),
            ];

            var order = new Order(userId, null, orderItems);

            var result = await repository.AddAsync(order, cancellationToken);
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);

            await distributedCache.SetAsync(
                pendingCheckoutKey,
                result.Id.Value.ToByteArray(),
                new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1) },
                CancellationToken.None
            );

            return result.Id;
        }
        finally
        {
            await distributedLocker.ReleaseLockAsync(
                CacheName,
                string.Empty,
                string.Empty,
                userIdStr,
                lockName,
                locker,
                logger,
                CancellationToken.None
            );
        }
    }

    internal static string PendingCheckoutKey(string userId)
    {
        return $"order-checkout-pending:{userId}";
    }
}
