using Marten.Events.Aggregation;

namespace BookWorm.Ordering.Infrastructure.EventStore.Projections;

internal sealed class OrderSummaryView
{
    [Identity]
    public Guid Id { get; set; }

    public Status Status { get; set; }
    public decimal TotalPrice { get; set; }
    public long Version { get; set; }
}

internal sealed class OrderSummaryViewProjection : SingleStreamProjection<OrderSummaryView, Guid>
{
    public OrderSummaryViewProjection()
    {
        Name = nameof(OrderSummaryView);

        // Opt into 2nd level caching of up to 1000
        // most recently encountered aggregates as a
        // performance optimization
        Options.CacheLimitPerTenant = 1000;

        // With large event stores of relatively small
        // event objects, moving this number up from the
        // default can greatly improve throughput and especially
        // improve projection rebuild times
        Options.BatchSize = 5000;
    }

    public static OrderSummaryView Create(OrderPlacedEvent @event)
    {
        return new()
        {
            Id = (Guid)@event.Order.Id,
            Status = Status.New,
            TotalPrice = @event.Order.TotalPrice,
        };
    }

    public static OrderSummaryView Apply(OrderSummaryView view, OrderPlacedEvent @event)
    {
        view.Id = (Guid)@event.Order.Id;
        view.Status = Status.New;
        view.TotalPrice = @event.Order.TotalPrice;
        return view;
    }

    public static OrderSummaryView Apply(OrderSummaryView view, OrderCancelledEvent @event)
    {
        view.Status = Status.Cancelled;
        view.TotalPrice = @event.Order.TotalPrice;
        return view;
    }

    public static OrderSummaryView Apply(OrderSummaryView view, OrderCompletedEvent @event)
    {
        view.Status = Status.Completed;
        view.TotalPrice = @event.Order.TotalPrice;
        return view;
    }
}
