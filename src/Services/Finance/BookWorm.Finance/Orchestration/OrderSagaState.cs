using System.ComponentModel;

namespace BookWorm.Finance.Orchestration;

public enum OrderStatus : byte
{
    [Description("Order Placed")]
    Placed = 0,

    [Description("Basket Deletion Failed")]
    BasketDeletionFailed = 1,

    [Description("Order Completed")]
    Completed = 2,

    [Description("Order Cancelled")]
    Cancelled = 3,

    [Description("Order Failed")]
    Failed = 4,

    [Description("Stock Reservation Failed")]
    StockReservationFailed = 5,
}

internal readonly record struct CustomerContact(string? FullName, string? Email)
{
    public string? FullName { get; } = string.IsNullOrWhiteSpace(FullName) ? null : FullName.Trim();

    public string? Email { get; } = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();

    public bool CanNotify =>
        !string.IsNullOrWhiteSpace(FullName) && !string.IsNullOrWhiteSpace(Email);

    internal CustomerContact WithEmail(string? email)
    {
        return new(FullName, email);
    }
}

internal sealed class OrderSagaState
{
    private OrderSagaState(
        Guid orderId,
        Guid basketId,
        CustomerContact customer,
        decimal totalMoney,
        int maxAttempts,
        DateTime orderPlacedDate,
        string? itemsJson
    )
    {
        if (orderId == Guid.Empty)
        {
            throw new InvalidOperationException("OrderId cannot be empty.");
        }

        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        if (maxAttempts <= 0)
        {
            throw new InvalidOperationException("MaxAttempts must be greater than zero.");
        }

        OrderId = orderId;
        BasketId = basketId;
        Customer = customer;
        TotalMoney = totalMoney;
        MaxAttempts = maxAttempts;
        OrderPlacedDate = orderPlacedDate;
        ItemsJson = itemsJson;
        Status = OrderStatus.Placed;
    }

    public Guid OrderId { get; }
    public Guid BasketId { get; private set; }
    public CustomerContact Customer { get; private set; }
    public decimal TotalMoney { get; private set; }
    public DateTime OrderPlacedDate { get; }
    public string? ItemsJson { get; }
    public OrderStatus Status { get; private set; }
    public int TimeoutRetryCount { get; private set; }
    public int MaxAttempts { get; }
    public bool StockReserved { get; private set; }
    public bool BasketDeleted { get; private set; }
    public string? FailureReason { get; private set; }

    public bool CanSendNotification => Customer.CanNotify;
    public bool HasExceededMaxRetries => TimeoutRetryCount >= MaxAttempts;

    public bool IsTerminal =>
        Status
            is OrderStatus.Completed
                or OrderStatus.Cancelled
                or OrderStatus.BasketDeletionFailed
                or OrderStatus.StockReservationFailed
                or OrderStatus.Failed;

    public static OrderSagaState Start(
        Guid orderId,
        Guid basketId,
        CustomerContact customer,
        decimal totalMoney,
        int maxAttempts,
        DateTime orderPlacedDate,
        string? itemsJson = null
    )
    {
        return new(
            orderId,
            basketId,
            customer,
            totalMoney,
            maxAttempts,
            orderPlacedDate,
            itemsJson
        );
    }

    public void MarkStockReserved(Guid basketId, decimal totalMoney)
    {
        EnsureNotTerminal(nameof(MarkStockReserved));
        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        if (StockReserved)
        {
            throw new InvalidOperationException(
                "Cannot mark stock reserved because stock has already been reserved."
            );
        }

        BasketId = basketId;
        TotalMoney = totalMoney;
        StockReserved = true;
    }

    public void FailStockReservation(
        Guid basketId,
        string? email,
        decimal totalMoney,
        string? reason = null
    )
    {
        EnsureNotTerminal(nameof(FailStockReservation));
        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        BasketId = basketId;
        Customer = Customer.WithEmail(email);
        TotalMoney = totalMoney;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Stock reservation failed." : reason;
        Status = OrderStatus.StockReservationFailed;
    }

    public void MarkBasketDeleted(Guid basketId, decimal totalMoney)
    {
        EnsureNotTerminal(nameof(MarkBasketDeleted));
        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        if (BasketDeleted)
        {
            throw new InvalidOperationException(
                "Cannot mark basket deleted because basket has already been deleted."
            );
        }

        BasketId = basketId;
        TotalMoney = totalMoney;
        BasketDeleted = true;
    }

    public void FailBasketDeletion(Guid basketId, string? email, decimal totalMoney)
    {
        EnsureNotTerminal(nameof(FailBasketDeletion));
        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        BasketId = basketId;
        Customer = Customer.WithEmail(email);
        TotalMoney = totalMoney;
        Status = OrderStatus.BasketDeletionFailed;
    }

    public void Complete(Guid basketId, CustomerContact customer, decimal totalMoney)
    {
        EnsureNotTerminal(nameof(Complete));
        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        BasketId = basketId;
        Customer = customer;
        TotalMoney = totalMoney;
        Status = OrderStatus.Completed;
    }

    public void Cancel(Guid basketId, CustomerContact customer, decimal totalMoney)
    {
        EnsureNotTerminal(nameof(Cancel));
        EnsureValidBasketId(basketId);
        EnsureValidAmount(totalMoney);

        BasketId = basketId;
        Customer = customer;
        TotalMoney = totalMoney;
        Status = OrderStatus.Cancelled;
    }

    public bool RecordTimeoutRetry()
    {
        EnsureNotTerminal(nameof(RecordTimeoutRetry));

        TimeoutRetryCount++;
        return !HasExceededMaxRetries;
    }

    public void CancelDueToMaxRetries()
    {
        EnsureNotTerminal(nameof(CancelDueToMaxRetries));

        if (TimeoutRetryCount < MaxAttempts)
        {
            throw new InvalidOperationException(
                $"Cannot cancel order due to max retries before reaching {MaxAttempts} attempts."
            );
        }

        Status = OrderStatus.Cancelled;
    }

    public void Fail(string? reason)
    {
        EnsureNotTerminal(nameof(Fail));

        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Order orchestration failed." : reason;
        Status = OrderStatus.Failed;
    }

    private void EnsureNotTerminal(string action)
    {
        if (IsTerminal)
        {
            throw new InvalidOperationException(
                $"Cannot apply '{action}' because order is already in terminal status '{Status}'."
            );
        }
    }

    private static void EnsureValidBasketId(Guid basketId)
    {
        if (basketId == Guid.Empty)
        {
            throw new InvalidOperationException("BasketId cannot be empty.");
        }
    }

    private static void EnsureValidAmount(decimal totalMoney)
    {
        if (totalMoney < 0)
        {
            throw new InvalidOperationException("Total money cannot be negative.");
        }
    }
}
