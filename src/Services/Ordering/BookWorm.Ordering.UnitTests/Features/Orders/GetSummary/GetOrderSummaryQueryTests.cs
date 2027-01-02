using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders.GetSummary;
using BookWorm.Ordering.Infrastructure.EventStore.Projections;
using Marten;
using ZiggyCreatures.Caching.Fusion;
using IQueryEventStore = Marten.Events.IQueryEventStore;

namespace BookWorm.Ordering.UnitTests.Features.Orders.GetSummary;

internal sealed class GetOrderSummaryQueryTests
{
    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenExistingOrderStream_WhenGettingOrderSummary_ThenShouldReturnSummaryWithStreamVersion(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.Completed, 125.50m)
        {
            Version = 2,
        };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var result = await handler.Handle(new(orderId), CancellationToken.None);

        // Assert
        result.Id.ShouldBe((Guid)orderId);
        result.Status.ShouldBe(Status.Completed);
        result.TotalPrice.ShouldBe(125.50m);
        result.Version.ShouldBe(2);
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenSpecificVersion_WhenGettingOrderSummary_ThenShouldReplayUpToRequestedVersion(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.New, 125.50m) { Version = 1 };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    1,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var result = await handler.Handle(new(orderId, 1), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(Status.New);
        result.Version.ShouldBe(1);
    }

    [Test]
    [OrderingAutoArguments(0)]
    [OrderingAutoArguments(-1)]
    internal async Task GivenNonPositiveVersion_WhenGettingOrderSummary_ThenShouldBypassCache(
        long requestedVersion,
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.New, 125.50m) { Version = 1 };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    requestedVersion,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var result = await handler.Handle(new(orderId, requestedVersion), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(Status.New);
        result.Version.ShouldBe(1);
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenTimestamp_WhenGettingOrderSummary_ThenShouldReplayAtRequestedTimestamp(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var at = DateTimeOffset.UtcNow.AddMinutes(-5);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.New, 125.50m) { Version = 1 };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    at,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var result = await handler.Handle(new(orderId, At: at), CancellationToken.None);

        // Assert
        result.Status.ShouldBe(Status.New);
        result.Version.ShouldBe(1);
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenMissingStream_WhenGettingOrderSummary_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((OrderSummary?)null);

        // Act
        Func<Task> act = async () => await handler.Handle(new(orderId), CancellationToken.None);

        // Assert
        await act.ShouldThrowAsync<NotFoundException>();
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenUnsetVersion_WhenGettingOrderSummary_ThenShouldReturnZeroVersion(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.New, 125.50m);

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var result = await handler.Handle(new(orderId), CancellationToken.None);

        // Assert
        result.Version.ShouldBe(0);
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenBuyerRoleAndOwnedOrder_WhenGettingOrderSummary_ThenShouldReturnSummary(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId,
        Order order
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.Completed, order.TotalPrice)
        {
            Version = 2,
        };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var result = await handler.Handle(new(orderId), CancellationToken.None);

        // Assert
        result.Id.ShouldBe((Guid)orderId);
        result.Status.ShouldBe(Status.Completed);
        result.TotalPrice.ShouldBe(order.TotalPrice);
        result.Version.ShouldBe(2);
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenRequestedVersion_WhenGettingOrderSummaryTwice_ThenShouldReturnFromCache(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.New, 125.50m) { Version = 1 };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    1,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var first = await handler.Handle(new(orderId, 1), CancellationToken.None);
        var second = await handler.Handle(new(orderId, 1), CancellationToken.None);

        // Assert
        first.Version.ShouldBe(1);
        second.Version.ShouldBe(1);
        eventsMock.Verify(
            e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    1,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [OrderingAutoArguments(Status.Completed)]
    [OrderingAutoArguments(Status.Cancelled)]
    internal async Task GivenTerminalOrder_WhenGettingOrderSummaryTwice_ThenShouldReturnFromCache(
        Status status,
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, status, 99.00m) { Version = 3 };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        var first = await handler.Handle(new(orderId), CancellationToken.None);
        var second = await handler.Handle(new(orderId), CancellationToken.None);

        // Assert
        first.Status.ShouldBe(status);
        second.Status.ShouldBe(status);
        eventsMock.Verify(
            e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenNonTerminalOrder_WhenGettingOrderSummaryTwice_ThenShouldNotCache(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.New, 99.00m) { Version = 1 };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        await handler.Handle(new(orderId), CancellationToken.None);
        await handler.Handle(new(orderId), CancellationToken.None);

        // Assert
        eventsMock.Verify(
            e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    null,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                ),
            Times.Exactly(2)
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenTimestamp_WhenGettingOrderSummaryTwice_ThenShouldNotCache(
        [Frozen] Mock<IQueryEventStore> eventsMock,
        [Frozen] Mock<IQuerySession> querySessionMock,
        OrderId orderId
    )
    {
        // Arrange
        querySessionMock.SetupGet(s => s.Events).Returns(eventsMock.Object);
        using var cache = new FusionCache(new FusionCacheOptions());
        var handler = new GetOrderSummaryHandler(querySessionMock.Object, cache);
        var at = DateTimeOffset.UtcNow.AddMinutes(-5);
        var expectedSummary = new OrderSummary((Guid)orderId, Status.Completed, 99.00m)
        {
            Version = 2,
        };

        eventsMock
            .Setup(e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    at,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(expectedSummary);

        // Act
        await handler.Handle(new(orderId, At: at), CancellationToken.None);
        await handler.Handle(new(orderId, At: at), CancellationToken.None);

        // Assert
        eventsMock.Verify(
            e =>
                e.AggregateStreamAsync<OrderSummary>(
                    (Guid)orderId,
                    0,
                    at,
                    null,
                    0,
                    It.IsAny<CancellationToken>()
                ),
            Times.Exactly(2)
        );
    }
}
