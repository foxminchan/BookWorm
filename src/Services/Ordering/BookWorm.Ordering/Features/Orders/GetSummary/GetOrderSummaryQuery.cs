using BookWorm.Chassis.Utilities.Guards;
using ZiggyCreatures.Caching.Fusion;

namespace BookWorm.Ordering.Features.Orders.GetSummary;

internal sealed record GetOrderSummaryQuery(
    [property: Description(OrderingDescriptions.AdminOnlyOtherUsersData)] OrderId Id,
    [property: Description("Optional stream version for point-in-time replay")]
        long? Version = null,
    [property: Description("Optional UTC timestamp for point-in-time replay")]
        DateTimeOffset? At = null
) : IQuery<OrderSummaryDto>;

internal sealed class GetOrderSummaryHandler(IQuerySession querySession, IFusionCache cache)
    : IQueryHandler<GetOrderSummaryQuery, OrderSummaryDto>
{
    public async ValueTask<OrderSummaryDto> Handle(
        GetOrderSummaryQuery request,
        CancellationToken cancellationToken
    )
    {
        var orderId = (Guid)request.Id;

        if (request is { Version: { } requestedVersion, At: null })
        {
            if (requestedVersion <= 0)
            {
                return await LoadSummaryAsync(orderId, requestedVersion, null, cancellationToken);
            }

            return await cache.GetOrSetAsync<OrderSummaryDto>(
                OrderingCacheKeys.OrderSummaryVersion(orderId, requestedVersion),
                async (ctx, ct) =>
                {
                    var dto = await LoadSummaryAsync(orderId, requestedVersion, null, ct);

                    if (dto.Version == requestedVersion)
                    {
                        return dto;
                    }

                    ctx.Options.SkipMemoryCacheWrite = true;
                    ctx.Options.SkipDistributedCacheWrite = true;

                    return dto;
                },
                options => options.SetDuration(TimeSpan.FromHours(1)),
                cancellationToken
            );
        }

        if (request.Version is not null || request.At is not null)
        {
            return await LoadSummaryAsync(orderId, request.Version, request.At, cancellationToken);
        }

        return await cache.GetOrSetAsync<OrderSummaryDto>(
            OrderingCacheKeys.OrderSummaryTerminal(orderId),
            async (ctx, ct) =>
            {
                var dto = await LoadSummaryAsync(orderId, null, null, ct);

                if (dto.Status is not (Status.Completed or Status.Cancelled))
                {
                    ctx.Options.SkipMemoryCacheWrite = true;
                    ctx.Options.SkipDistributedCacheWrite = true;
                }

                return dto;
            },
            options => options.SetDuration(TimeSpan.FromHours(1)),
            cancellationToken
        );
    }

    private async Task<OrderSummaryDto> LoadSummaryAsync(
        Guid orderId,
        long? requestedVersion,
        DateTimeOffset? at,
        CancellationToken cancellationToken
    )
    {
        var summary = await querySession.Events.AggregateStreamAsync<OrderSummary>(
            orderId,
            requestedVersion ?? 0,
            at,
            token: cancellationToken
        );

        Guard.Against.NotFound(summary, orderId);

        return new(summary.Id, summary.Status, summary.TotalPrice, summary.Version);
    }
}
