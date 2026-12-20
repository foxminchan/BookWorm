using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Ordering.Features.Orders.GetHistory;

internal sealed record GetOrderHistoryQuery(
    [property: Description("Only 'ADMIN' role can retrieve other users' data")] OrderId Id
) : IQuery<IReadOnlyList<OrderEventHistoryDto>>;

internal sealed class GetOrderHistoryHandler(IQuerySession querySession, IFusionCache cache)
    : IQueryHandler<GetOrderHistoryQuery, IReadOnlyList<OrderEventHistoryDto>>
{
    private static readonly FusionCacheEntryOptions _immutableCacheOptions = new()
    {
        Duration = TimeSpan.FromHours(1),
        DistributedCacheDuration = TimeSpan.FromHours(1),
    };

    public async ValueTask<IReadOnlyList<OrderEventHistoryDto>> Handle(
        GetOrderHistoryQuery request,
        CancellationToken cancellationToken
    )
    {
        var orderId = (Guid)request.Id;
        var key = OrderingCacheKeys.OrderHistoryTerminal(orderId);

        var cached = await cache.TryGetAsync<IReadOnlyList<OrderEventHistoryDto>>(
            key,
            token: cancellationToken
        );
        if (cached is { HasValue: true, Value: not null })
        {
            return cached.Value;
        }

        var events = await querySession.Events.FetchStreamAsync(orderId, token: cancellationToken);

        if (events.Count == 0)
        {
            throw new NotFoundException($"Order event stream with id {orderId} not found.");
        }

        var history = events.ToOrderEventHistoryDtos();

        if (history.Any(e => e.Status is Status.Completed or Status.Cancelled))
        {
            await cache.SetAsync(key, history, _immutableCacheOptions, cancellationToken);
        }

        return history;
    }
}
