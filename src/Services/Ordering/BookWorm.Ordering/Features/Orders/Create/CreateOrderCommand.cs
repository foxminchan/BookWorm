using System.Globalization;
using BookWorm.Catalog.Grpc.Services;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Ordering.Extensions;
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
    IBookService bookService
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

        var locker = await distributedLocker.AcquireLockAsync(
            CacheName,
            string.Empty,
            string.Empty,
            userIdStr,
            lockName,
            TimeSpan.FromMinutes(1),
            logger,
            cancellationToken
        );

        try
        {
            if (locker is null)
            {
                throw new InvalidOperationException("Other process is already creating an order");
            }

            var basketItems = await basketService.GetBasket(cancellationToken);

            if (basketItems.Items.Count == 0)
            {
                throw new OrderingDomainException("Cannot create an order from an empty basket.");
            }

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

                    if (book.Status != BookStatus.InStock)
                    {
                        throw new OrderingDomainException(
                            $"Book '{book.Id}' is not available for purchase (status: {book.Status})."
                        );
                    }

                    decimal? bookPrice = book.PriceSale ?? book.Price;

                    return new OrderItem(
                        Guid.Parse(book.Id),
                        item.Quantity,
                        Convert.ToDecimal(bookPrice, CultureInfo.InvariantCulture)
                    );
                }),
            ];

            var order = new Order(userId, null, orderItems);

            var result = await repository.AddAsync(order, cancellationToken);
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return result.Id;
        }
        finally
        {
            if (locker is not null)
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
    }
}
