using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Ordering.Features.Orders.GetHistory;

internal sealed record GetOrderHistoryQuery(
    [property: Description(OrderingDescriptions.AdminOnlyOtherUsersData)] OrderId Id
) : IQuery<IReadOnlyList<OrderEventHistoryDto>>;

internal sealed class GetOrderHistoryHandler(IQuerySession querySession, IFusionCache cache)
    : IQueryHandler<GetOrderHistoryQuery, IReadOnlyList<OrderEventHistoryDto>>
{
    public async ValueTask<IReadOnlyList<OrderEventHistoryDto>> Handle(
        GetOrderHistoryQuery request,
        CancellationToken cancellationToken
    )
    {
        var orderId = (Guid)request.Id;

        return await cache.GetOrSetAsync<IReadOnlyList<OrderEventHistoryDto>>(
            OrderingCacheKeys.OrderHistoryTerminal(orderId),
            async (ctx, ct) =>
            {
                var events = await querySession.Events.FetchStreamAsync(orderId, token: ct);

                if (events.Count == 0)
                {
                    throw new NotFoundException($"Order event stream with id {orderId} not found.");
                }

                var history = events.ToOrderEventHistoryDtos();

                if (!history.Any(e => e.Status is Status.Completed or Status.Cancelled))
                {
                    ctx.Options.SkipMemoryCacheWrite = true;
                    ctx.Options.SkipDistributedCacheWrite = true;
                }

                return history;
            },
            options => options.SetDuration(TimeSpan.FromHours(1)),
            cancellationToken
        );
    }
}
