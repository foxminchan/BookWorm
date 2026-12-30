using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using BookWorm.Ordering.Extensions;
using BookWorm.Ordering.Infrastructure.EventStore.Diagnostic;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using SessionOptions = Marten.Services.SessionOptions;

namespace BookWorm.Ordering.Infrastructure.EventStore.Handlers;

internal sealed class OrderEventHandler(
    OrderingDbContext dbContext,
    IDocumentStore documentStore,
    IDocumentSession documentSession,
    IActivityScope activityScope,
    ClaimsPrincipal claimsPrincipal,
    ILogger<OrderEventHandler> logger
)
    : INotificationHandler<OrderPlacedEvent>,
        INotificationHandler<OrderCompletedEvent>,
        INotificationHandler<OrderCancelledEvent>
{
    public async ValueTask Handle(
        OrderCancelledEvent notification,
        CancellationToken cancellationToken
    )
    {
        var orderId = (Guid)notification.Order.Id;
        OrderingTrace.LogOrderCancelled(logger, orderId, Status.Cancelled);
        await ExecuteInSessionAsync(session =>
            session.GetAndUpdate<OrderSummary>(
                orderId,
                notification,
                activityScope,
                cancellationToken: cancellationToken
            )
        );
    }

    public async ValueTask Handle(
        OrderCompletedEvent notification,
        CancellationToken cancellationToken
    )
    {
        var orderId = (Guid)notification.Order.Id;
        OrderingTrace.LogOrderCompleted(logger, orderId, Status.Completed);
        await ExecuteInSessionAsync(session =>
            session.GetAndUpdate<OrderSummary>(
                orderId,
                notification,
                activityScope,
                cancellationToken: cancellationToken
            )
        );
    }

    public async ValueTask Handle(
        OrderPlacedEvent notification,
        CancellationToken cancellationToken
    )
    {
        var orderId = (Guid)notification.Order.Id;
        OrderingTrace.LogOrderPlaced(logger, orderId, Status.New);
        await ExecuteInSessionAsync(session =>
            session.Add<OrderSummary>(orderId, notification, activityScope, cancellationToken)
        );
    }

    private async Task ExecuteInSessionAsync(Func<IDocumentSession, Task> action)
    {
        if (dbContext.Database.CurrentTransaction?.GetDbTransaction() is NpgsqlTransaction tx)
        {
            await using var transactionalSession = documentStore.LightweightSession(
                SessionOptions.ForTransaction(tx)
            );
            transactionalSession.PropagateUserId(claimsPrincipal);
            await action(transactionalSession);
            return;
        }

        documentSession.PropagateUserId(claimsPrincipal);
        await action(documentSession);
    }
}
