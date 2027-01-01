using BookWorm.Catalog.Grpc.Services;
using BookWorm.Chassis.CQRS;
using BookWorm.Ordering.Extensions;
using ZiggyCreatures.Caching.Fusion.Locking.Distributed;

namespace BookWorm.Ordering.Features.Orders.Create;

[Transactional]
internal sealed record CreateOrderCommand : ICommand<CreateOrderResult>;

internal sealed class CreateOrderHandler(
    IOrderRepository repository,
    IBuyerRepository buyerRepository,
    ClaimsPrincipal claimsPrincipal,
    IFusionCacheDistributedLocker distributedLocker,
    ILogger<CreateOrderHandler> logger,
    IBasketService basketService,
    IBookService bookService
) : ICommandHandler<CreateOrderCommand, CreateOrderResult>
{
    private const string CacheName = "ordering";

    public async ValueTask<CreateOrderResult> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken
    )
    {
        var userId = claimsPrincipal.GetUserId().ToBuyerId();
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
                throw new InvalidOperationException(
                    "Another request is already creating an order."
                );
            }

            var buyer = await buyerRepository.GetByIdAsync((Guid)userId, cancellationToken);
            if (buyer is null)
            {
                return new CreateOrderResult.BuyerNotFoundError(userIdStr);
            }

            var basketItems = await basketService.GetBasket(cancellationToken);

            if (basketItems.Items.Count == 0)
            {
                return new CreateOrderResult.EmptyBasketError(
                    "Cannot create an order from an empty basket."
                );
            }

            var response = await bookService.GetBooksByIdsAsync(
                basketItems.Items.Select(item => item.Id),
                cancellationToken
            );

            var booksById = response?.Books.ToDictionary(
                b => b.Id,
                StringComparer.OrdinalIgnoreCase
            ) ?? [];

            List<OrderItem> orderItems = [];
            foreach (var item in basketItems.Items)
            {
                if (!booksById.TryGetValue(item.Id, out var book))
                {
                    return new CreateOrderResult.BookNotFoundError(item.Id);
                }

                if (book.Status != BookStatus.InStock)
                {
                    return new CreateOrderResult.BookUnavailableError(book.Id, book.Status);
                }

                decimal? bookPrice = book.PriceSale ?? book.Price;

                orderItems.Add(
                    new(
                        BookId.From(Guid.Parse(book.Id)),
                        item.Quantity,
                        bookPrice.GetValueOrDefault()
                    )
                );
            }

            var order = new Order(userId, null, orderItems);

            var result = await repository.AddAsync(order, cancellationToken);
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
            return new CreateOrderResult.Success(result.Id);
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
