using BookWorm.Contracts;
using BookWorm.Finance.Domain.AggregatesModel.OrderAggregate;

namespace BookWorm.Finance.Features.Orders.Orchestration.Extensions;

internal static class OrderIntegrationExtensions
{
    extension(Order order)
    {
        public PlaceOrderCommand ToPlaceOrderCommand(TaskOrchestrationContext context)
        {
            return new(
                order.BasketId,
                order.Customer.FullName,
                order.Customer.Email,
                order.Id,
                order.TotalMoney.Amount
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        public DeleteBasketCompleteCommand ToDeleteBasketCompleteCommand(
            TaskOrchestrationContext context
        )
        {
            return new(order.Id, order.TotalMoney.Amount)
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        public DeleteBasketFailedCommand ToDeleteBasketFailedCommand(
            TaskOrchestrationContext context
        )
        {
            return new(order.BasketId, order.Customer.Email, order.Id, order.TotalMoney.Amount)
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        public CompleteOrderCommand ToCompleteOrderCommand(TaskOrchestrationContext context)
        {
            return new(
                order.Id,
                order.Customer.FullName!,
                order.Customer.Email!,
                order.TotalMoney.Amount
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        public CancelOrderCommand ToCancelOrderCommand(TaskOrchestrationContext context)
        {
            return new(
                order.Id,
                order.Customer.FullName!,
                order.Customer.Email!,
                order.TotalMoney.Amount
            )
            {
                Id = context.NewGuid(),
                CreationDate = context.CurrentUtcDateTime,
            };
        }

        public OrderOrchestrationResult ToOrchestrationResult()
        {
            return new(
                order.Id,
                order.BasketId,
                order.Customer.FullName,
                order.Customer.Email,
                order.TotalMoney.Amount,
                order.Status switch
                {
                    OrderStatus.Placed => OrderOrchestrationStatus.Placed,
                    OrderStatus.BasketDeletionFailed =>
                        OrderOrchestrationStatus.BasketDeletionFailed,
                    OrderStatus.Completed => OrderOrchestrationStatus.Completed,
                    OrderStatus.Cancelled => OrderOrchestrationStatus.Cancelled,
                    OrderStatus.Failed => OrderOrchestrationStatus.Failed,
                    _ => throw new ArgumentOutOfRangeException(
                        nameof(order),
                        order.Status,
                        "Unsupported order status."
                    ),
                },
                order.TimeoutRetryCount,
                order.OrderPlacedDate,
                order.FailureReason
            );
        }
    }
}
