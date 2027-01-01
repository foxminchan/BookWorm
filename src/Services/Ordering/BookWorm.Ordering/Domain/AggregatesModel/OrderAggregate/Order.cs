using System.ComponentModel.DataAnnotations.Schema;

namespace BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;

public sealed class Order() : AuditableEntity<OrderId>, IAggregateRoot, ISoftDelete
{
    private readonly List<OrderItem> _orderItems = [];

    public Order(BuyerId buyerId, string? note, IEnumerable<OrderItem> orderItems)
        : this()
    {
        BuyerId = buyerId;
        Note = note;
        Status = Status.New;
        _orderItems = [.. orderItems];
        RegisterDomainEvent(new OrderPlacedEvent(this));
    }

    public Status Status { get; private set; }
    public string? Note { get; private set; }
    public BuyerId BuyerId { get; }
    public Buyer? Buyer { get; private set; } = null!;

    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

    [NotMapped]
    public decimal TotalPrice => OrderItems.Sum(item => item.GetTotalPrice());

    public bool IsDeleted { get; set; }

    /// <summary>
    ///     Marks the order as deleted by setting the IsDeleted flag to true.
    ///     This performs a soft delete operation, preserving the order data while indicating it should be treated as deleted.
    /// </summary>
    public void Delete()
    {
        IsDeleted = true;
    }

    /// <summary>
    ///     Marks the order as completed if it is currently in a new state.
    /// </summary>
    /// <returns>The current order instance with its status updated to complete.</returns>
    /// <exception cref="OrderingDomainException">
    ///     Thrown when the order is not in <see cref="Status.New" /> status.
    /// </exception>
    /// <remarks>
    ///     This method only transitions orders from New status to Completed status.
    ///     When successful, this method raises an OrderCompletedEvent domain event.
    /// </remarks>
    public Order MarkAsCompleted()
    {
        return Transition(
            OrderLifecycleAction.Complete,
            Status.Completed,
            "complete",
            static order => new OrderCompletedEvent(order)
        );
    }

    /// <summary>
    ///     Marks the order as cancelled if it is in the New status.
    /// </summary>
    /// <returns>The current order instance with its status updated to cancel.</returns>
    /// <exception cref="OrderingDomainException">
    ///     Thrown when the order is not in <see cref="Status.New" /> status.
    /// </exception>
    /// <remarks>
    ///     When successfully cancelled, it updates the status to Cancelled and raises an OrderCancelledEvent.
    /// </remarks>
    public Order MarkAsCanceled()
    {
        return Transition(
            OrderLifecycleAction.Cancel,
            Status.Cancelled,
            "cancel",
            static order => new OrderCancelledEvent(order)
        );
    }

    private Order Transition(
        OrderLifecycleAction action,
        Status targetStatus,
        string actionVerb,
        Func<Order, DomainEvent> createEvent
    )
    {
        var currentStage = Status switch
        {
            Status.New => OrderLifecycleStage.Pending,
            Status.Completed => OrderLifecycleStage.Completed,
            Status.Cancelled => OrderLifecycleStage.Cancelled,
            _ => OrderLifecycleStage.NotCreated,
        };

        var (_, transitions) = OrderLifecycleDecider.Instance.Handle(
            new(action, DateTime.UtcNow),
            new(currentStage, Id, BuyerId)
        );

        if (transitions.Length == 0)
        {
            throw new OrderingDomainException(
                $"Cannot {actionVerb} order in '{Status}' status; "
                    + $"only '{Status.New}' orders can be "
                    + $"{(actionVerb == "complete" ? "completed" : "cancelled")}."
            );
        }

        Status = targetStatus;
        RegisterDomainEvent(createEvent(this));
        return this;
    }
}
