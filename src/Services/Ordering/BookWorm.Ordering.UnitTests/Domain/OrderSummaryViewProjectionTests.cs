using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Domain.Events;
using BookWorm.Ordering.Infrastructure.EventStore.Projections;

namespace BookWorm.Ordering.UnitTests.Domain;

internal sealed class OrderSummaryViewProjectionTests
{
    [Test]
    public void GivenConstructor_WhenInstantiated_ThenShouldInitializeProjectionOptions()
    {
        var projection = new OrderSummaryViewProjection();
        projection.ShouldNotBeNull();
        projection.Name.ShouldBe(nameof(OrderSummaryView));
    }

    [Test]
    [OrderingAutoDataSource]
    internal void GivenOrderPlacedEvent_WhenApplied_ThenShouldUpdateStatusToNewAndSetTotalPrice(
        Order order
    )
    {
        // Arrange
        var info = new OrderSummaryView();
        var orderPlacedEvent = new OrderPlacedEvent(order);

        // Act
        var result = OrderSummaryViewProjection.Apply(info, orderPlacedEvent);

        // Assert
        result.Id.ShouldBe((Guid)order.Id);
        result.Status.ShouldBe(Status.New);
        result.TotalPrice.ShouldBe(order.TotalPrice);
    }

    [Test]
    [OrderingAutoDataSource]
    internal void GivenOrderCancelledEvent_WhenApplied_ThenShouldUpdateStatusToCancelledAndSetTotalPrice(
        Order order
    )
    {
        // Arrange
        var info = new OrderSummaryView();
        var @event = new OrderCancelledEvent(order);

        // Act
        var result = OrderSummaryViewProjection.Apply(info, @event);

        // Assert
        result.Status.ShouldBe(Status.Cancelled);
        result.TotalPrice.ShouldBe(order.TotalPrice);
    }

    [Test]
    [OrderingAutoDataSource]
    internal void GivenOrderCompletedEvent_WhenApplied_ThenShouldUpdateStatusToCompletedAndSetTotalPrice(
        Order order
    )
    {
        // Arrange
        var info = new OrderSummaryView();
        var @event = new OrderCompletedEvent(order);

        // Act
        var result = OrderSummaryViewProjection.Apply(info, @event);

        // Assert
        result.Status.ShouldBe(Status.Completed);
        result.TotalPrice.ShouldBe(order.TotalPrice);
    }

    [Test]
    [OrderingAutoDataSource]
    internal void GivenExistingOrderSummary_WhenApplyingOrderPlacedEvent_ThenShouldUpdateExistingInfo(
        Order order
    )
    {
        // Arrange
        var info = new OrderSummaryView
        {
            Id = Guid.CreateVersion7(),
            Status = Status.Completed,
            TotalPrice = 999.99m,
        };
        var orderPlacedEvent = new OrderPlacedEvent(order);

        // Act
        var result = OrderSummaryViewProjection.Apply(info, orderPlacedEvent);

        // Assert
        result.ShouldBeSameAs(info); // Should modify the same object
        result.Id.ShouldBe((Guid)order.Id);
        result.Status.ShouldBe(Status.New);
        result.TotalPrice.ShouldBe(order.TotalPrice);
    }

    [Test]
    [OrderingAutoDataSource]
    internal void GivenExistingOrderSummary_WhenApplyingOrderCancelledEvent_ThenShouldUpdateExistingInfo(
        Order order
    )
    {
        // Arrange
        var info = new OrderSummaryView
        {
            Id = Guid.CreateVersion7(),
            Status = Status.New,
            TotalPrice = 999.99m,
        };
        var @event = new OrderCancelledEvent(order);

        // Act
        var result = OrderSummaryViewProjection.Apply(info, @event);

        // Assert
        result.ShouldBeSameAs(info); // Should modify the same object
        result.Status.ShouldBe(Status.Cancelled);
        result.TotalPrice.ShouldBe(order.TotalPrice);
    }

    [Test]
    [OrderingAutoDataSource]
    internal void GivenExistingOrderSummary_WhenApplyingOrderCompletedEvent_ThenShouldUpdateExistingInfo(
        Order order
    )
    {
        // Arrange
        var info = new OrderSummaryView
        {
            Id = Guid.CreateVersion7(),
            Status = Status.New,
            TotalPrice = 999.99m,
        };
        var @event = new OrderCompletedEvent(order);

        // Act
        var result = OrderSummaryViewProjection.Apply(info, @event);

        // Assert
        result.ShouldBeSameAs(info); // Should modify the same object
        result.Status.ShouldBe(Status.Completed);
        result.TotalPrice.ShouldBe(order.TotalPrice);
    }
}
