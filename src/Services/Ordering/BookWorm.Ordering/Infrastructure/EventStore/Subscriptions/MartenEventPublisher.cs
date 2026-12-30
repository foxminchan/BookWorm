using BookWorm.Chassis.OpenTelemetry;
using BookWorm.Chassis.OpenTelemetry.ActivityScope;
using JasperFx.Events.Daemon;
using Marten.Subscriptions;

namespace BookWorm.Ordering.Infrastructure.EventStore.Subscriptions;

internal sealed class MartenEventPublisher(
    IServiceScopeFactory scopeFactory,
    IActivityScope activityScope,
    ILogger<MartenEventPublisher> logger
) : SubscriptionBase
{
    private const string ProcessEventsActivityName =
        $"{nameof(MartenEventPublisher)}/{nameof(ProcessEventsAsync)}";

    public override async Task<IChangeListener> ProcessEventsAsync(
        EventRange page,
        ISubscriptionController controller,
        IDocumentOperations operations,
        CancellationToken cancellationToken
    )
    {
        var lastProcessed = page.SequenceFloor;

        try
        {
            foreach (var @event in page.Events)
            {
                var parentContext = TelemetryPropagator.Extract(
                    @event.Headers,
                    ExtractTraceContextFromEventMetadata
                );

                await activityScope.Run(
                    ProcessEventsActivityName,
                    async (_, ct) =>
                    {
                        using var scope = scopeFactory.CreateScope();
                        var eventDispatcher =
                            scope.ServiceProvider.GetRequiredService<IEventDispatcher>();

                        if (@event.Data is DomainEvent domainEvent)
                        {
                            var userId = ExtractUserIdFromEventMetadata(@event.Headers);
                            var buyerId = GetBuyerId(domainEvent);
                            if (buyerId.HasValue)
                            {
                                var buyerRepository =
                                    scope.ServiceProvider.GetRequiredService<IBuyerRepository>();
                                var buyer = await buyerRepository.GetByIdAsync(buyerId.Value, ct);
                                var eventUserContext =
                                    scope.ServiceProvider.GetRequiredService<EventUserContext>();
                                eventUserContext.FullName = buyer?.Name;
                                eventUserContext.Email = buyer?.Email;
                            }

                            await eventDispatcher.DispatchAsync(domainEvent, userId, ct);
                        }
                    },
                    new()
                    {
                        Kind = ActivityKind.Consumer,
                        Tags =
                        {
                            {
                                BookWorm.Chassis.OpenTelemetry.TelemetryTags.EventHandling.Event,
                                @event.Data.GetType().Name
                            },
                        },
                        Parent = parentContext.ActivityContext,
                    },
                    cancellationToken
                );

                lastProcessed = @event.Sequence;
            }

            return NullChangeListener.Instance;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exc)
        {
            logger.LogError(
                exc,
                "Error while processing Marten Subscription at sequence {LastProcessed}: {ExceptionMessage}",
                lastProcessed,
                exc.Message
            );

            await controller.ReportCriticalFailureAsync(exc, lastProcessed);

            return NullChangeListener.Instance;
        }
    }

    private IEnumerable<string> ExtractTraceContextFromEventMetadata(
        Dictionary<string, object>? headers,
        string key
    )
    {
        try
        {
            if (headers is null || !headers.TryGetValue(key, out var value))
            {
                return [];
            }

            var stringValue = value.ToString();

            return !string.IsNullOrEmpty(stringValue) ? [stringValue] : [];
        }
        catch (Exception exc)
        {
            logger.LogError(
                exc,
                "Failed to extract trace context from event metadata for key '{Key}'",
                key
            );

            return [];
        }
    }

    private static Guid? GetBuyerId(DomainEvent domainEvent)
    {
        return domainEvent switch
        {
            OrderPlacedEvent e => (Guid)e.Order.BuyerId,
            OrderCompletedEvent e => (Guid)e.Order.BuyerId,
            OrderCancelledEvent e => (Guid)e.Order.BuyerId,
            _ => null,
        };
    }

    private static string? ExtractUserIdFromEventMetadata(Dictionary<string, object>? headers)
    {
        if (headers is null || !headers.TryGetValue(EventBusHeaders.UserId, out var value))
        {
            return null;
        }

        return value.ToString();
    }
}
