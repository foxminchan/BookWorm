using BookWorm.Contracts;

namespace BookWorm.Finance.Orchestration;

internal static class OrderCommandMappings
{
    extension(OrderSagaState state)
    {
        internal ReserveStockCommand ToReserveStockCommand(TaskOrchestrationContext context)
        {
            return new(
                state.OrderId,
                state.BasketId,
                state.Customer.Email,
                state.TotalMoney,
                state.ItemsJson
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal ReleaseStockCommand ToReleaseStockCommand(TaskOrchestrationContext context)
        {
            return new(state.OrderId, state.ItemsJson)
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal PlaceOrderCommand ToPlaceOrderCommand(TaskOrchestrationContext context)
        {
            return new(
                state.BasketId,
                state.Customer.FullName,
                state.Customer.Email,
                state.OrderId,
                state.TotalMoney
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal DeleteBasketCompleteCommand ToDeleteBasketCompleteCommand(
            TaskOrchestrationContext context
        )
        {
            return new(state.OrderId, state.TotalMoney)
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal DeleteBasketFailedCommand ToDeleteBasketFailedCommand(
            TaskOrchestrationContext context
        )
        {
            return new(state.BasketId, state.Customer.Email, state.OrderId, state.TotalMoney)
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal CompleteOrderCommand ToCompleteOrderCommand(TaskOrchestrationContext context)
        {
            return new(
                state.OrderId,
                state.Customer.FullName!,
                state.Customer.Email!,
                state.TotalMoney
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal CancelOrderCommand ToCancelOrderCommand(TaskOrchestrationContext context)
        {
            return new(
                state.OrderId,
                state.Customer.FullName!,
                state.Customer.Email!,
                state.TotalMoney
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        internal OrderOrchestrationResult ToOrchestrationResult()
        {
            return new(
                state.OrderId,
                state.BasketId,
                state.Customer.FullName,
                state.Customer.Email,
                state.TotalMoney,
                state.Status,
                state.TimeoutRetryCount,
                state.OrderPlacedDate,
                state.FailureReason
            );
        }
    }
}

internal static class OrderOrchestrationContextExtensions
{
    private static readonly TaskOptions _activityRetryOptions = TaskOptions.FromRetryPolicy(
        new(3, TimeSpan.FromSeconds(5), 2.0)
    );

    extension(TaskOrchestrationContext context)
    {
        internal Task PublishActivityAsync(string activityName, object command)
        {
            return context.CallActivityAsync(activityName, command, _activityRetryOptions);
        }

        internal void SetOrderStatus(OrderSagaState state)
        {
            context.SetCustomStatus(
                new
                {
                    state.OrderId,
                    Status = state.Status.ToString(),
                    state.StockReserved,
                    state.BasketDeleted,
                    state.TimeoutRetryCount,
                    state.FailureReason,
                }
            );
        }
    }
}
