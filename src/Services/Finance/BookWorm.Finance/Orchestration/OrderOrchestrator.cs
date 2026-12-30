using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;

namespace BookWorm.Finance.Orchestration;

public sealed class OrderOrchestrator
{
    [Function(nameof(OrderOrchestrator))]
    public async Task<OrderOrchestrationResult> RunAsync(
        [OrchestrationTrigger] TaskOrchestrationContext context,
        OrderOrchestrationInput input
    )
    {
        ArgumentNullException.ThrowIfNull(input);

        var logger = context.CreateReplaySafeLogger<OrderOrchestrator>();
        var state = OrderSagaState.Start(
            input.OrderId,
            input.BasketId,
            new(input.FullName, input.Email),
            input.TotalMoney,
            input.MaxAttempts,
            context.CurrentUtcDateTime,
            input.ItemsJson
        );

        var compensations = new OrderSagaCompensations(context);
        context.SetOrderStatus(state);

        logger.LogInformation(
            "[OrderOrchestrator] Order orchestration started for {OrderId} (InstanceId: {InstanceId})",
            state.OrderId,
            context.InstanceId
        );

        try
        {
            await context.PublishActivityAsync(
                nameof(PublishReserveStockActivity),
                state.ToReserveStockCommand(context)
            );

            if (state.CanSendNotification)
            {
                compensations.AddCompensation(
                    nameof(PublishCancelOrderActivity),
                    state.ToCancelOrderCommand(context)
                );
            }

            // Register order-failure compensation before entering the wait loop so
            // stock/basket timeouts never leave the order orphaned in Status.New.
            compensations.AddCompensation(
                nameof(PublishDeleteBasketFailedActivity),
                state.ToDeleteBasketFailedCommand(context)
            );

            var events = CreateExternalEventTasks(context);

            while (state is { IsTerminal: false, HasExceededMaxRetries: false })
            {
                var result = await DispatchNextEventAsync(
                    context,
                    events,
                    state,
                    compensations,
                    input.MaxRetryTimeout,
                    logger
                );

                if (result is null)
                {
                    continue;
                }

                compensations.Clear();
                return result;
            }

            state.CancelDueToMaxRetries();
            context.SetOrderStatus(state);

            logger.LogWarning(
                "[OrderOrchestrator] Max retries ({MaxAttempts}) exceeded for {OrderId}; cancelling order",
                state.MaxAttempts,
                state.OrderId
            );

            await compensations.CompensateAsync();
            return state.ToOrchestrationResult();
        }
        catch (Exception ex) when (ex is TaskFailedException or InvalidOperationException)
        {
            logger.LogError(
                ex,
                "[OrderOrchestrator] Error in order processing saga for {OrderId}; executing compensations",
                state.OrderId
            );

            if (!state.IsTerminal)
            {
                state.Fail(ex.Message);
                context.SetOrderStatus(state);
            }

            await compensations.CompensateAsync();
            return state.ToOrchestrationResult();
        }
    }

    private static async Task<OrderOrchestrationResult?> DispatchNextEventAsync(
        TaskOrchestrationContext context,
        ExternalEventTasks events,
        OrderSagaState state,
        OrderSagaCompensations compensations,
        TimeSpan retryTimeout,
        ILogger logger
    )
    {
        var winner = await WaitForNextEventAsync(context, events, state, retryTimeout);

        if (winner == events.StockReserved)
        {
            await HandleStockReservedAsync(
                context,
                await events.StockReserved,
                state,
                compensations
            );
            return null;
        }

        if (winner == events.StockReservationFailed)
        {
            return await HandleStockReservationFailedAsync(
                context,
                await events.StockReservationFailed,
                state,
                logger
            );
        }

        if (winner == events.BasketDeletedComplete)
        {
            await HandleBasketDeletedCompleteAsync(
                context,
                await events.BasketDeletedComplete,
                state
            );
            return null;
        }

        if (winner == events.BasketDeletedFailed)
        {
            return await HandleBasketDeletedFailedAsync(
                context,
                await events.BasketDeletedFailed,
                state,
                logger
            );
        }

        if (winner == events.OrderCompleted)
        {
            return await HandleOrderCompletedAsync(
                context,
                await events.OrderCompleted,
                state,
                logger
            );
        }

        if (winner == events.OrderCancelled)
        {
            return await HandleOrderCancelledAsync(
                context,
                await events.OrderCancelled,
                events,
                state,
                retryTimeout,
                logger
            );
        }

        await HandleTimeoutAsync(context, state, logger);
        return null;
    }

    private static async Task HandleStockReservedAsync(
        TaskOrchestrationContext context,
        StockReservedIntegrationEvent @event,
        OrderSagaState state,
        OrderSagaCompensations compensations
    )
    {
        state.MarkStockReserved(@event.BasketId, @event.TotalMoney);
        context.SetOrderStatus(state);

        // Register stock release compensation before proceeding to basket deletion
        compensations.AddCompensation(
            nameof(PublishReleaseStockActivity),
            state.ToReleaseStockCommand(context)
        );

        await context.PublishActivityAsync(
            nameof(PublishPlaceOrderActivity),
            state.ToPlaceOrderCommand(context)
        );
    }

    private static async Task<OrderOrchestrationResult> HandleStockReservationFailedAsync(
        TaskOrchestrationContext context,
        StockReservationFailedIntegrationEvent @event,
        OrderSagaState state,
        ILogger logger
    )
    {
        state.FailStockReservation(@event.BasketId, @event.Email, @event.TotalMoney, @event.Reason);
        context.SetOrderStatus(state);

        logger.LogError(
            "[OrderOrchestrator] Stock reservation failed for {OrderId}: {Reason}",
            state.OrderId,
            state.FailureReason
        );

        await context.PublishActivityAsync(
            nameof(PublishDeleteBasketFailedActivity),
            state.ToDeleteBasketFailedCommand(context)
        );

        return state.ToOrchestrationResult();
    }

    private static async Task HandleBasketDeletedCompleteAsync(
        TaskOrchestrationContext context,
        BasketDeletedCompleteIntegrationEvent @event,
        OrderSagaState state
    )
    {
        state.MarkBasketDeleted(@event.BasketId, @event.TotalMoney);
        context.SetOrderStatus(state);

        await context.PublishActivityAsync(
            nameof(PublishDeleteBasketCompleteActivity),
            state.ToDeleteBasketCompleteCommand(context)
        );
    }

    private static async Task<OrderOrchestrationResult> HandleBasketDeletedFailedAsync(
        TaskOrchestrationContext context,
        BasketDeletedFailedIntegrationEvent @event,
        OrderSagaState state,
        ILogger logger
    )
    {
        state.FailBasketDeletion(@event.BasketId, @event.Email, @event.TotalMoney);
        context.SetOrderStatus(state);

        logger.LogError("[OrderOrchestrator] Basket deletion failed for {OrderId}", state.OrderId);

        if (state.StockReserved)
        {
            await context.PublishActivityAsync(
                nameof(PublishReleaseStockActivity),
                state.ToReleaseStockCommand(context)
            );
        }

        await context.PublishActivityAsync(
            nameof(PublishDeleteBasketFailedActivity),
            state.ToDeleteBasketFailedCommand(context)
        );

        return state.ToOrchestrationResult();
    }

    private static async Task<OrderOrchestrationResult> HandleOrderCompletedAsync(
        TaskOrchestrationContext context,
        OrderStatusChangedToCompleteIntegrationEvent @event,
        OrderSagaState state,
        ILogger logger
    )
    {
        state.Complete(@event.BasketId, new(@event.FullName, @event.Email), @event.TotalMoney);
        context.SetOrderStatus(state);

        logger.LogInformation(
            "[OrderOrchestrator] Order orchestration completed for {OrderId}",
            state.OrderId
        );

        if (state.CanSendNotification)
        {
            await context.PublishActivityAsync(
                nameof(PublishCompleteOrderActivity),
                state.ToCompleteOrderCommand(context)
            );
        }

        return state.ToOrchestrationResult();
    }

    private static async Task<OrderOrchestrationResult> HandleOrderCancelledAsync(
        TaskOrchestrationContext context,
        OrderStatusChangedToCancelIntegrationEvent @event,
        ExternalEventTasks events,
        OrderSagaState state,
        TimeSpan retryTimeout,
        ILogger logger
    )
    {
        if (!state.StockReserved)
        {
            // A ReserveStockCommand was already published at orchestration start.
            // Wait (bounded by retryTimeout) for its outcome so we neither leak an
            // in-flight reservation nor emit ReleaseStockCommand prematurely.
            using var cancelWaitCts = new CancellationTokenSource();
            var cancelWaitTimeout = context.CreateTimer(retryTimeout, cancelWaitCts.Token);
            var stockOutcome = await Task.WhenAny(
                events.StockReserved,
                events.StockReservationFailed,
                cancelWaitTimeout
            );

            if (stockOutcome != cancelWaitTimeout)
            {
                await cancelWaitCts.CancelAsync();
            }

            if (stockOutcome == events.StockReserved)
            {
                var reservedEvent = await events.StockReserved;
                state.MarkStockReserved(reservedEvent.BasketId, reservedEvent.TotalMoney);
                context.SetOrderStatus(state);
            }
            else if (stockOutcome == cancelWaitTimeout)
            {
                logger.LogWarning(
                    "[OrderOrchestrator] Timed out waiting for in-flight stock reservation while cancelling {OrderId}",
                    state.OrderId
                );
            }
        }

        state.Cancel(@event.BasketId, new(@event.FullName, @event.Email), @event.TotalMoney);
        context.SetOrderStatus(state);

        logger.LogInformation(
            "[OrderOrchestrator] Order orchestration cancelled for {OrderId}",
            state.OrderId
        );

        if (state.StockReserved)
        {
            await context.PublishActivityAsync(
                nameof(PublishReleaseStockActivity),
                state.ToReleaseStockCommand(context)
            );
        }

        if (state.CanSendNotification)
        {
            await context.PublishActivityAsync(
                nameof(PublishCancelOrderActivity),
                state.ToCancelOrderCommand(context)
            );
        }

        return state.ToOrchestrationResult();
    }

    private static async Task HandleTimeoutAsync(
        TaskOrchestrationContext context,
        OrderSagaState state,
        ILogger logger
    )
    {
        var shouldRetry = state.RecordTimeoutRetry();
        context.SetOrderStatus(state);

        if (!shouldRetry)
        {
            return;
        }

        var pendingStep = (state.StockReserved, state.BasketDeleted) switch
        {
            (false, _) => "Stock reservation",
            (true, false) => "Order placement",
            _ => "Order completion",
        };

        logger.LogWarning(
            "[OrderOrchestrator] {Step} timed out for {OrderId}; retry {Attempt}/{MaxAttempts}",
            pendingStep,
            state.OrderId,
            state.TimeoutRetryCount,
            state.MaxAttempts
        );

        if (!state.StockReserved)
        {
            await context.PublishActivityAsync(
                nameof(PublishReserveStockActivity),
                state.ToReserveStockCommand(context)
            );
        }
        else if (!state.BasketDeleted)
        {
            await context.PublishActivityAsync(
                nameof(PublishPlaceOrderActivity),
                state.ToPlaceOrderCommand(context)
            );
        }
    }

    private static ExternalEventTasks CreateExternalEventTasks(TaskOrchestrationContext context)
    {
        return new(
            context.WaitForExternalEvent<StockReservedIntegrationEvent>(
                OrderOrchestrationExternalEvents.StockReserved
            ),
            context.WaitForExternalEvent<StockReservationFailedIntegrationEvent>(
                OrderOrchestrationExternalEvents.StockReservationFailed
            ),
            context.WaitForExternalEvent<BasketDeletedCompleteIntegrationEvent>(
                OrderOrchestrationExternalEvents.BasketDeletedComplete
            ),
            context.WaitForExternalEvent<BasketDeletedFailedIntegrationEvent>(
                OrderOrchestrationExternalEvents.BasketDeletedFailed
            ),
            context.WaitForExternalEvent<OrderStatusChangedToCompleteIntegrationEvent>(
                OrderOrchestrationExternalEvents.OrderCompleted
            ),
            context.WaitForExternalEvent<OrderStatusChangedToCancelIntegrationEvent>(
                OrderOrchestrationExternalEvents.OrderCancelled
            )
        );
    }

    private static async Task<Task> WaitForNextEventAsync(
        TaskOrchestrationContext context,
        ExternalEventTasks events,
        OrderSagaState state,
        TimeSpan retryTimeout
    )
    {
        if (state is { StockReserved: true, BasketDeleted: true })
        {
            return await Task.WhenAny(events.OrderCompleted, events.OrderCancelled);
        }

        using var timeoutCts = new CancellationTokenSource();
        var timeoutTask = context.CreateTimer(retryTimeout, timeoutCts.Token);

        List<Task> pendingTasks = [events.OrderCompleted, events.OrderCancelled, timeoutTask];

        if (!state.StockReserved)
        {
            pendingTasks.Add(events.StockReserved);
            pendingTasks.Add(events.StockReservationFailed);
        }
        else if (!state.BasketDeleted)
        {
            pendingTasks.Add(events.BasketDeletedComplete);
            pendingTasks.Add(events.BasketDeletedFailed);
        }

        var winner = await Task.WhenAny(pendingTasks);
        if (winner != timeoutTask)
        {
            await timeoutCts.CancelAsync();
        }

        return winner;
    }
}
