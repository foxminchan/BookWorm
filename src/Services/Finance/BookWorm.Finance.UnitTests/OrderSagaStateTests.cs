using BookWorm.Finance.Orchestration;

namespace BookWorm.Finance.UnitTests;

public sealed class OrderSagaStateTests
{
    private static readonly DateTime _fixedUtcNow = new(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void GivenValidParameters_WhenStartingSaga_ThenShouldInitializeState()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();

        var state = OrderSagaState.Start(
            orderId,
            basketId,
            new("John Doe", "john@example.com"),
            99.99m,
            3,
            _fixedUtcNow
        );

        state.OrderId.ShouldBe(orderId);
        state.BasketId.ShouldBe(basketId);
        state.Customer.FullName.ShouldBe("John Doe");
        state.Customer.Email.ShouldBe("john@example.com");
        state.TotalMoney.ShouldBe(99.99m);
        state.Status.ShouldBe(OrderStatus.Placed);
        state.MaxAttempts.ShouldBe(3);
        state.TimeoutRetryCount.ShouldBe(0);
        state.StockReserved.ShouldBeFalse();
        state.BasketDeleted.ShouldBeFalse();
        state.CanSendNotification.ShouldBeTrue();
    }

    [Test]
    public void GivenInvalidParameters_WhenStartingSaga_ThenShouldThrowInvalidOperationException()
    {
        var validId = Guid.CreateVersion7();

        Should.Throw<InvalidOperationException>(() =>
            OrderSagaState.Start(Guid.Empty, validId, new("John", "j@e.com"), 10m, 3, _fixedUtcNow)
        );
        Should.Throw<InvalidOperationException>(() =>
            OrderSagaState.Start(validId, Guid.Empty, new("John", "j@e.com"), 10m, 3, _fixedUtcNow)
        );
        Should.Throw<InvalidOperationException>(() =>
            OrderSagaState.Start(validId, validId, new("John", "j@e.com"), 10m, 0, _fixedUtcNow)
        );
        Should.Throw<InvalidOperationException>(() =>
            OrderSagaState.Start(validId, validId, new("John", "j@e.com"), -1m, 3, _fixedUtcNow)
        );
    }

    [Test]
    public void GivenPlacedState_WhenMarkingStockReserved_ThenShouldUpdateStateAndRejectDuplicate()
    {
        var state = CreatePlacedState();
        var newBasketId = Guid.CreateVersion7();

        state.MarkStockReserved(newBasketId, 55.50m);

        state.StockReserved.ShouldBeTrue();
        state.BasketId.ShouldBe(newBasketId);
        state.TotalMoney.ShouldBe(55.50m);

        Should.Throw<InvalidOperationException>(() => state.MarkStockReserved(newBasketId, 55.50m));
    }

    [Test]
    public void GivenPlacedState_WhenFailingStockReservation_ThenShouldBecomeTerminalWithReason()
    {
        var state = CreatePlacedState();

        state.FailStockReservation(state.BasketId, "failed@example.com", 40m, "Out of stock");

        state.Status.ShouldBe(OrderStatus.StockReservationFailed);
        state.IsTerminal.ShouldBeTrue();
        state.FailureReason.ShouldBe("Out of stock");
        state.Customer.Email.ShouldBe("failed@example.com");
    }

    [Test]
    public void GivenPlacedState_WhenMarkingBasketDeleted_ThenShouldUpdateStateAndRejectDuplicate()
    {
        var state = CreatePlacedState();
        var newBasketId = Guid.CreateVersion7();

        state.MarkBasketDeleted(newBasketId, 55.50m);

        state.BasketDeleted.ShouldBeTrue();
        state.BasketId.ShouldBe(newBasketId);
        state.TotalMoney.ShouldBe(55.50m);

        Should.Throw<InvalidOperationException>(() => state.MarkBasketDeleted(newBasketId, 55.50m));
    }

    [Test]
    public void GivenPlacedState_WhenFailing_ThenShouldBecomeTerminalWithReason()
    {
        var state = CreatePlacedState();

        state.Fail("Downstream activity failed");

        state.Status.ShouldBe(OrderStatus.Failed);
        state.IsTerminal.ShouldBeTrue();
        state.FailureReason.ShouldBe("Downstream activity failed");
    }

    [Test]
    public void GivenPlacedState_WhenFailingBasketDeletion_ThenShouldBecomeTerminalAndBlockFurtherTransitions()
    {
        var state = CreatePlacedState();

        state.FailBasketDeletion(state.BasketId, "failed@example.com", 40m);

        state.Status.ShouldBe(OrderStatus.BasketDeletionFailed);
        state.IsTerminal.ShouldBeTrue();
        state.Customer.Email.ShouldBe("failed@example.com");

        Should.Throw<InvalidOperationException>(() =>
            state.Complete(state.BasketId, new("John", "john@example.com"), 40m)
        );
    }

    [Test]
    public void GivenPlacedState_WhenRetryingAndExceedingMaxAttempts_ThenShouldAllowCancelDueToMaxRetries()
    {
        var state = CreatePlacedState(2);

        state.RecordTimeoutRetry().ShouldBeTrue();
        state.TimeoutRetryCount.ShouldBe(1);
        state.HasExceededMaxRetries.ShouldBeFalse();

        state.RecordTimeoutRetry().ShouldBeFalse();
        state.TimeoutRetryCount.ShouldBe(2);
        state.HasExceededMaxRetries.ShouldBeTrue();

        state.CancelDueToMaxRetries();

        state.Status.ShouldBe(OrderStatus.Cancelled);
        state.IsTerminal.ShouldBeTrue();
    }

    [Test]
    public void GivenPlacedState_WhenCancellingBeforeMaxRetries_ThenShouldThrowInvalidOperationException()
    {
        var state = CreatePlacedState();
        state.RecordTimeoutRetry().ShouldBeTrue();

        Should.Throw<InvalidOperationException>(state.CancelDueToMaxRetries);
    }

    [Test]
    public void GivenEmptyBasketId_WhenUpdatingState_ThenShouldThrowInvalidOperationException()
    {
        var state = CreatePlacedState();
        var customer = new CustomerContact("John Doe", "john@example.com");

        Should.Throw<InvalidOperationException>(() => state.MarkBasketDeleted(Guid.Empty, 50m));
        Should.Throw<InvalidOperationException>(() =>
            state.FailBasketDeletion(Guid.Empty, "john@example.com", 50m)
        );
        Should.Throw<InvalidOperationException>(() => state.Complete(Guid.Empty, customer, 50m));
        Should.Throw<InvalidOperationException>(() => state.Cancel(Guid.Empty, customer, 50m));
    }

    [Test]
    public void GivenCustomerContact_WhenComparingAndCheckingCanNotify_ThenShouldTrimAndCompareByValue()
    {
        new CustomerContact("John Doe", "john@example.com").ShouldBe(
            new("John Doe", "john@example.com")
        );
        new CustomerContact("  Jane  ", " jane@example.com ").FullName.ShouldBe("Jane");
        new CustomerContact("  Jane  ", " jane@example.com ").Email.ShouldBe("jane@example.com");
        new CustomerContact("  ", null).CanNotify.ShouldBeFalse();
    }

    private static OrderSagaState CreatePlacedState(int maxAttempts = 3)
    {
        return OrderSagaState.Start(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            new("John Doe", "john@example.com"),
            99.99m,
            maxAttempts,
            _fixedUtcNow
        );
    }
}
