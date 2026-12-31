using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.SubscriptionAggregate;
using BookWorm.Ordering.WebHooks.Domain.Events;
using BookWorm.Ordering.WebHooks.Features.Subscriptions.DomainEventHandlers;
using Microsoft.Extensions.Logging;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Subscriptions.DomainEventHandlers;

public sealed class WebhookSubscriptionAutoDisabledDomainEventHandlerTests
{
    [Test]
    public async Task GivenAutoDisabledDomainEvent_WhenHandled_ThenShouldLogError()
    {
        // Arrange
        var logger = new Mock<ILogger<WebhookSubscriptionAutoDisabledDomainEventHandler>>();
        var handler = new WebhookSubscriptionAutoDisabledDomainEventHandler(logger.Object);
        var subscriptionId = WebhookSubscriptionId.From(Guid.CreateVersion7());
        var domainEvent = new WebhookSubscriptionAutoDisabledDomainEvent(
            subscriptionId,
            "https://example.com/webhook",
            10,
            "Exceeded max consecutive terminal failures"
        );

        // Act
        await handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        logger.Verify(
            l =>
                l.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>(
                        (v, _) =>
                            v != null
                            && v.ToString()!.Contains(subscriptionId.ToString())
                            && v.ToString()!.Contains("https://example.com/webhook")
                            && v.ToString()!.Contains("10")
                            && v.ToString()!.Contains("Exceeded max consecutive terminal failures")
                    ),
                    null,
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }
}
