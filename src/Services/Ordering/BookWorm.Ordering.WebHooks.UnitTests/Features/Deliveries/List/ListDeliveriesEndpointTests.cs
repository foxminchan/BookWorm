using BookWorm.Ordering.WebHooks.Domain.AggregatesModel.DeliveryAggregate;
using BookWorm.Ordering.WebHooks.Features.Deliveries;
using BookWorm.Ordering.WebHooks.Features.Deliveries.List;
using BookWorm.SharedKernel.Results;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Ordering.WebHooks.UnitTests.Features.Deliveries.List;

public sealed class ListDeliveriesEndpointTests
{
    private readonly ListDeliveriesEndpoint _endpoint = new();
    private readonly Mock<ISender> _senderMock = new();

    [Test]
    public async Task GivenFilter_WhenHandlingRequest_ThenShouldSendQueryAndReturnOk()
    {
        // Arrange
        var subscriptionId = Guid.CreateVersion7();
        var filter = new ListDeliveriesFilter(WebhookDeliveryStatus.Failed, 2, 25);
        PagedResult<WebhookDeliveryDto> expectedResult = [with([], 2, 25, 0)];

        _senderMock
            .Setup(x =>
                x.Send(
                    It.Is<ListDeliveriesQuery>(q =>
                        q.SubscriptionId == subscriptionId
                        && q.Status == WebhookDeliveryStatus.Failed
                        && q.PageIndex == 2
                        && q.PageSize == 25
                    ),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedResult);

        // Act
        var result = await _endpoint.HandleAsync(
            subscriptionId,
            filter,
            _senderMock.Object,
            CancellationToken.None
        );

        // Assert
        result.ShouldBeOfType<Ok<PagedResult<WebhookDeliveryDto>>>();
        result.Value.ShouldBe(expectedResult);
        _senderMock.Verify(
            s =>
                s.Send(
                    It.Is<ListDeliveriesQuery>(q =>
                        q.SubscriptionId == subscriptionId
                        && q.Status == WebhookDeliveryStatus.Failed
                        && q.PageIndex == 2
                        && q.PageSize == 25
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
