using BookWorm.Contracts;
using BookWorm.Finance.Activities;
using BookWorm.Finance.Orchestration;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging.Abstractions;

namespace BookWorm.Finance.UnitTests;

public sealed class OrderOrchestratorTests
{
    private static readonly DateTime _fixedUtcNow = new(2026, 5, 1, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public async Task GivenHappyPath_WhenBasketDeletedAndOrderCompleted_ThenShouldPublishCommandsAndComplete()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 75.25m)
        );
        await harness.WaitForActivityCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.BasketDeletedComplete,
            new BasketDeletedCompleteIntegrationEvent(orderId, basketId, 75.25m)
        );
        await harness.WaitForActivityCountAsync(3);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCompleted,
            new OrderStatusChangedToCompleteIntegrationEvent(
                orderId,
                basketId,
                "Jane Doe",
                "jane@example.com",
                75.25m
            )
        );

        var result = await runTask;

        result.OrderId.ShouldBe(orderId);
        result.BasketId.ShouldBe(basketId);
        result.FullName.ShouldBe("Jane Doe");
        result.Email.ShouldBe("jane@example.com");
        result.TotalMoney.ShouldBe(75.25m);
        result.FinalStatus.ShouldBe(OrderStatus.Completed);
        result.TimeoutRetryCount.ShouldBe(0);
        result.OrderPlacedDate.ShouldBe(_fixedUtcNow);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishDeleteBasketCompleteActivity),
                nameof(PublishCompleteOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenStockReservationFailed_WhenEventReceived_ThenShouldPublishDeleteBasketFailedAndFinalize()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReservationFailed,
            new StockReservationFailedIntegrationEvent(
                orderId,
                basketId,
                "oos@example.com",
                99.99m,
                "Insufficient stock"
            )
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.StockReservationFailed);
        result.FailureReason.ShouldBe("Insufficient stock");
        result.Email.ShouldBe("oos@example.com");

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishDeleteBasketFailedActivity),
            ]);
    }

    [Test]
    public async Task GivenBasketDeletionFailed_WhenEventReceived_ThenShouldPublishFailedCommandAndFinalize()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 120.00m)
        );
        await harness.WaitForActivityCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.BasketDeletedFailed,
            new BasketDeletedFailedIntegrationEvent(
                orderId,
                basketId,
                "failed@example.com",
                120.00m
            )
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.BasketDeletionFailed);
        result.Email.ShouldBe("failed@example.com");
        result.TotalMoney.ShouldBe(120.00m);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishReleaseStockActivity),
                nameof(PublishDeleteBasketFailedActivity),
            ]);

        var failedCmd = harness
            .CalledActivities[3]
            .Input.ShouldBeOfType<DeleteBasketFailedCommand>();
        failedCmd.OrderId.ShouldBe(orderId);
        failedCmd.BasketId.ShouldBe(basketId);
        failedCmd.Email.ShouldBe("failed@example.com");
        failedCmd.TotalMoney.ShouldBe(120.00m);
    }

    [Test]
    public async Task GivenOrderCancelled_WhenEventReceived_ThenShouldPublishCancelCommandAndFinalize()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCancelled,
            new OrderStatusChangedToCancelIntegrationEvent(
                orderId,
                basketId,
                "Bob Doe",
                "bob@example.com",
                180.00m
            )
        );
        await harness.WaitForTimerCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReservationFailed,
            new StockReservationFailedIntegrationEvent(
                orderId,
                basketId,
                "bob@example.com",
                180.00m,
                "Out of stock"
            )
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Cancelled);
        result.FullName.ShouldBe("Bob Doe");
        result.Email.ShouldBe("bob@example.com");
        result.TotalMoney.ShouldBe(180.00m);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([nameof(PublishReserveStockActivity), nameof(PublishCancelOrderActivity)]);
    }

    [Test]
    public async Task GivenOrderCancelledBeforeStockReserved_WhenInFlightReservationSucceeds_ThenShouldReleaseStockAndCancel()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCancelled,
            new OrderStatusChangedToCancelIntegrationEvent(
                orderId,
                basketId,
                "Bob Doe",
                "bob@example.com",
                180.00m
            )
        );
        await harness.WaitForTimerCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 180.00m)
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Cancelled);
        result.FullName.ShouldBe("Bob Doe");
        result.Email.ShouldBe("bob@example.com");
        result.TotalMoney.ShouldBe(180.00m);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishReleaseStockActivity),
                nameof(PublishCancelOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenOrderCancelledBeforeStockReserved_WhenWaitTimesOut_ThenShouldCancelWithoutReleasingStock()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCancelled,
            new OrderStatusChangedToCancelIntegrationEvent(
                orderId,
                basketId,
                "Bob Doe",
                "bob@example.com",
                180.00m
            )
        );
        await harness.WaitForTimerCountAsync(2);
        await harness.FireNextTimerAsync(runTask);

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Cancelled);
        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([nameof(PublishReserveStockActivity), nameof(PublishCancelOrderActivity)]);
    }

    [Test]
    public async Task GivenTimeouts_WhenMaxAttemptsExceeded_ThenShouldRetryAndCancel()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId, maxAttempts: 3);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        // Fire 3 consecutive timeouts (2 retries + final cancellation)
        for (var i = 0; i < 3; i++)
        {
            await harness.FireNextTimerAsync(runTask);
        }

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Cancelled);
        result.TimeoutRetryCount.ShouldBe(3);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishReserveStockActivity),
                nameof(PublishReserveStockActivity),
                nameof(PublishDeleteBasketFailedActivity),
                nameof(PublishCancelOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenStockReserved_WhenBasketDeletionTimesOut_ThenShouldRetryPlaceOrderAndCancel()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId, maxAttempts: 2);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 75.25m)
        );
        await harness.WaitForActivityCountAsync(2);

        for (var i = 0; i < 2; i++)
        {
            await harness.FireNextTimerAsync(runTask);
        }

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Cancelled);
        result.TimeoutRetryCount.ShouldBe(2);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishReleaseStockActivity),
                nameof(PublishDeleteBasketFailedActivity),
                nameof(PublishCancelOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenMissingNotificationDetails_WhenOrderCompleted_ThenShouldSkipNotificationCommand()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId, null, null);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCompleted,
            new OrderStatusChangedToCompleteIntegrationEvent(orderId, basketId, null, null, 50.00m)
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Completed);
        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([nameof(PublishReserveStockActivity)]);
    }

    [Test]
    public async Task GivenSameInputs_WhenReplayed_ThenShouldProduceDeterministicResultAndCommands()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);

        async Task<(OrderOrchestrationResult Result, string[] Activities)> ExecuteAsync()
        {
            var harness = new OrchestratorTestHarness(input);
            var task = new OrderOrchestrator().RunAsync(harness.Context.Object, input);
            harness.CompleteExternalEvent(
                OrderOrchestrationExternalEvents.StockReserved,
                new StockReservedIntegrationEvent(orderId, basketId, 99.99m)
            );
            await harness.WaitForActivityCountAsync(2);
            harness.CompleteExternalEvent(
                OrderOrchestrationExternalEvents.BasketDeletedComplete,
                new BasketDeletedCompleteIntegrationEvent(orderId, basketId, 99.99m)
            );
            await harness.WaitForActivityCountAsync(3);
            harness.CompleteExternalEvent(
                OrderOrchestrationExternalEvents.OrderCompleted,
                new OrderStatusChangedToCompleteIntegrationEvent(
                    orderId,
                    basketId,
                    "John Doe",
                    "john@example.com",
                    99.99m
                )
            );
            var res = await task;
            return (res, harness.CalledActivities.Select(a => a.Name).ToArray());
        }

        var (firstResult, firstActivities) = await ExecuteAsync();
        var (secondResult, secondActivities) = await ExecuteAsync();

        secondResult.ShouldBe(firstResult);
        secondActivities.ShouldBe(firstActivities);
    }

    [Test]
    public async Task GivenActivityFailureAfterBasketDeleted_WhenTaskFailedExceptionThrown_ThenShouldCompensateInLifoOrderAndFail()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        harness.FailActivity(
            nameof(PublishDeleteBasketCompleteActivity),
            new TaskFailedException(
                nameof(PublishDeleteBasketCompleteActivity),
                1,
                new InvalidOperationException("Kafka broker unavailable")
            )
        );

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 99.99m)
        );
        await harness.WaitForActivityCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.BasketDeletedComplete,
            new BasketDeletedCompleteIntegrationEvent(orderId, basketId, 99.99m)
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Failed);
        result.FailureReason.ShouldNotBeNullOrWhiteSpace();
        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishDeleteBasketCompleteActivity),
                nameof(PublishReleaseStockActivity),
                nameof(PublishDeleteBasketFailedActivity),
                nameof(PublishCancelOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenCompensationFailure_WhenCompensatingInLifoOrder_ThenShouldContinueRemainingCompensations()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        harness.FailActivity(
            nameof(PublishDeleteBasketCompleteActivity),
            new TaskFailedException(
                nameof(PublishDeleteBasketCompleteActivity),
                1,
                new InvalidOperationException("Downstream failure")
            )
        );
        harness.FailActivity(
            nameof(PublishDeleteBasketFailedActivity),
            new InvalidOperationException("Compensation failure")
        );

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 99.99m)
        );
        await harness.WaitForActivityCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.BasketDeletedComplete,
            new BasketDeletedCompleteIntegrationEvent(orderId, basketId, 99.99m)
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Failed);
        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishDeleteBasketCompleteActivity),
                nameof(PublishReleaseStockActivity),
                nameof(PublishDeleteBasketFailedActivity),
                nameof(PublishCancelOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenOrderPlaced_WhenWaitingForCompletion_ThenShouldNotArmRetryTimerAndShouldComplete()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId, maxAttempts: 2);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 99.99m)
        );
        await harness.WaitForActivityCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.BasketDeletedComplete,
            new BasketDeletedCompleteIntegrationEvent(orderId, basketId, 99.99m)
        );
        await harness.WaitForActivityCountAsync(3);

        // Once stock is reserved and basket is deleted, no short retry timer should be created.
        harness.Context.Verify(
            c => c.CreateTimer(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2)
        );
        harness.Context.Verify(
            c => c.CreateTimer(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Never
        );

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCompleted,
            new OrderStatusChangedToCompleteIntegrationEvent(
                orderId,
                basketId,
                "John Doe",
                "john@example.com",
                99.99m
            )
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Completed);
        result.TimeoutRetryCount.ShouldBe(0);

        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishDeleteBasketCompleteActivity),
                nameof(PublishCompleteOrderActivity),
            ]);
    }

    [Test]
    public async Task GivenPlaceOrderActivityFailure_WhenTaskFailedExceptionThrown_ThenShouldFailWithoutSendingCancelOrder()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        harness.FailActivity(
            nameof(PublishReserveStockActivity),
            new TaskFailedException(
                nameof(PublishReserveStockActivity),
                1,
                new InvalidOperationException("Kafka broker unavailable")
            )
        );

        var result = await new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        result.FinalStatus.ShouldBe(OrderStatus.Failed);
        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([nameof(PublishReserveStockActivity)]);
    }

    [Test]
    public async Task GivenOrderCancelledAfterStockReserved_WhenRun_ThenShouldReleaseStockAndSendCancelOrder()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var input = CreateInput(orderId, basketId);
        var harness = new OrchestratorTestHarness(input);

        var runTask = new OrderOrchestrator().RunAsync(harness.Context.Object, input);

        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.StockReserved,
            new StockReservedIntegrationEvent(orderId, basketId, 99.99m)
        );
        await harness.WaitForActivityCountAsync(2);
        harness.CompleteExternalEvent(
            OrderOrchestrationExternalEvents.OrderCancelled,
            new OrderStatusChangedToCancelIntegrationEvent(
                orderId,
                basketId,
                "John Doe",
                "john@example.com",
                99.99m
            )
        );

        var result = await runTask;

        result.FinalStatus.ShouldBe(OrderStatus.Cancelled);
        harness
            .CalledActivities.Select(a => a.Name)
            .ShouldBe([
                nameof(PublishReserveStockActivity),
                nameof(PublishPlaceOrderActivity),
                nameof(PublishReleaseStockActivity),
                nameof(PublishCancelOrderActivity),
            ]);
    }

    private static OrderOrchestrationInput CreateInput(
        Guid orderId,
        Guid basketId,
        string? fullName = "John Doe",
        string? email = "john@example.com",
        int maxAttempts = 3
    )
    {
        return new(
            orderId,
            basketId,
            fullName,
            email,
            99.99m,
            maxAttempts,
            TimeSpan.FromMinutes(30)
        );
    }

    private sealed class OrchestratorTestHarness
    {
        private readonly Lock _activitiesLock = new();
        private readonly SemaphoreSlim _activityCalled = new(0);
        private readonly Dictionary<string, TaskCompletionSource<object>> _externalEvents = [];
        private readonly Dictionary<string, Exception> _failingActivities = [];
        private readonly SemaphoreSlim _timerCreated = new(0);
        private readonly Queue<TaskCompletionSource> _timers = [];
        private readonly Lock _timersLock = new();
        private int _timersCreated;

        public OrchestratorTestHarness(OrderOrchestrationInput input)
        {
            var nextGuidSequence = 0;
            Context.Setup(c => c.InstanceId).Returns(input.OrderId.ToString());
            Context.Setup(c => c.CurrentUtcDateTime).Returns(_fixedUtcNow);
            Context
                .Setup(c => c.NewGuid())
                .Returns(() => Guid.Parse($"00000000-0000-0000-0000-{++nextGuidSequence:d12}"));
            Context.Setup(c => c.GetInput<OrderOrchestrationInput>()).Returns(input);
            Context
                .Setup(c => c.CreateReplaySafeLogger<OrderOrchestrator>())
                .Returns(NullLogger<OrderOrchestrator>.Instance);
            Context
                .Setup(c => c.CreateReplaySafeLogger<OrderSagaCompensations>())
                .Returns(NullLogger<OrderSagaCompensations>.Instance);

            Context
                .Setup(c =>
                    c.CallActivityAsync(
                        It.IsAny<TaskName>(),
                        It.IsAny<object?>(),
                        It.IsAny<TaskOptions?>()
                    )
                )
                .Returns<TaskName, object?, TaskOptions?>(
                    (name, payload, _) =>
                    {
                        lock (_activitiesLock)
                        {
                            CalledActivities.Add((name.Name, payload));
                        }

                        _activityCalled.Release();
                        if (_failingActivities.TryGetValue(name.Name, out var ex))
                        {
                            return Task.FromException(ex);
                        }

                        return Task.CompletedTask;
                    }
                );

            SetupExternalEvent<StockReservedIntegrationEvent>(
                OrderOrchestrationExternalEvents.StockReserved
            );
            SetupExternalEvent<StockReservationFailedIntegrationEvent>(
                OrderOrchestrationExternalEvents.StockReservationFailed
            );
            SetupExternalEvent<BasketDeletedCompleteIntegrationEvent>(
                OrderOrchestrationExternalEvents.BasketDeletedComplete
            );
            SetupExternalEvent<BasketDeletedFailedIntegrationEvent>(
                OrderOrchestrationExternalEvents.BasketDeletedFailed
            );
            SetupExternalEvent<OrderStatusChangedToCompleteIntegrationEvent>(
                OrderOrchestrationExternalEvents.OrderCompleted
            );
            SetupExternalEvent<OrderStatusChangedToCancelIntegrationEvent>(
                OrderOrchestrationExternalEvents.OrderCancelled
            );

            Context
                .Setup(c => c.CreateTimer(It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
                .Returns<DateTime, CancellationToken>((_, ct) => CreateTimerTask(ct));
            Context
                .Setup(c => c.CreateTimer(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .Returns<TimeSpan, CancellationToken>((_, ct) => CreateTimerTask(ct));
        }

        public Mock<TaskOrchestrationContext> Context { get; } = new();
        public List<(string Name, object? Input)> CalledActivities { get; } = [];

        private Task CreateTimerTask(CancellationToken ct)
        {
            var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            ct.Register(() => tcs.TrySetCanceled(ct));
            lock (_timersLock)
            {
                _timers.Enqueue(tcs);
            }

            Interlocked.Increment(ref _timersCreated);
            _timerCreated.Release();
            return tcs.Task;
        }

        public void FailActivity(string activityName, Exception exception)
        {
            _failingActivities[activityName] = exception;
        }

        public void CompleteExternalEvent<T>(string eventName, T payload)
            where T : notnull
        {
            _externalEvents[eventName].TrySetResult(payload);
        }

        public async Task WaitForActivityCountAsync(int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (true)
            {
                lock (_activitiesLock)
                {
                    if (CalledActivities.Count >= count)
                    {
                        return;
                    }
                }

                var remaining = deadline - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero || !await _activityCalled.WaitAsync(remaining))
                {
                    throw new TimeoutException($"Timed out waiting for {count} activities.");
                }
            }
        }

        public async Task WaitForTimerCountAsync(int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (true)
            {
                if (Volatile.Read(ref _timersCreated) >= count)
                {
                    return;
                }

                var remaining = deadline - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero || !await _timerCreated.WaitAsync(remaining))
                {
                    throw new TimeoutException($"Timed out waiting for {count} timers.");
                }
            }
        }

        public async Task FireNextTimerAsync(Task? orchestrationTask = null)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);

            while (true)
            {
                TaskCompletionSource? nextTimer = null;
                lock (_timersLock)
                {
                    while (_timers.Count > 0 && _timers.Peek().Task.IsCompleted)
                    {
                        _timers.Dequeue();
                    }

                    if (_timers.Count > 0)
                    {
                        nextTimer = _timers.Dequeue();
                    }
                }

                if (nextTimer is not null)
                {
                    nextTimer.TrySetResult();
                    await Task.Yield();
                    return;
                }

                if (orchestrationTask?.IsCompleted == true)
                {
                    await orchestrationTask;
                    throw new InvalidOperationException(
                        "Orchestration completed before creating the expected timer."
                    );
                }

                if (DateTime.UtcNow > deadline)
                {
                    throw new TimeoutException("Timed out waiting for orchestration timer.");
                }

                await Task.Yield();
            }
        }

        private void SetupExternalEvent<T>(string eventName)
        {
            var tcs = new TaskCompletionSource<object>(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            _externalEvents[eventName] = tcs;

            Context
                .Setup(c => c.WaitForExternalEvent<T>(eventName, It.IsAny<CancellationToken>()))
                .Returns(async () => (T)await tcs.Task);
        }
    }
}
