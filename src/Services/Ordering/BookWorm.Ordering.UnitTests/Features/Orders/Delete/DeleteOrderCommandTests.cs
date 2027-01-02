using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders.Delete;
using Mediator;

namespace BookWorm.Ordering.UnitTests.Features.Orders.Delete;

public sealed class DeleteOrderCommandTests
{
    private readonly DeleteOrderHandler _handler;
    private readonly OrderId _orderId;
    private readonly Mock<IOrderRepository> _repositoryMock;

    public DeleteOrderCommandTests()
    {
        var order = BookWormFixtureFactory.Create(new OrderingCustomization()).Create<Order>();
        _orderId = order.Id;

        _repositoryMock = new();

        // Setup default mock for UnitOfWork
        _repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _handler = new(_repositoryMock.Object);
    }

    [Test]
    public async Task GivenExistingOrder_WhenHandlingDeleteCommand_ThenShouldCallSoftDeleteAsync()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.SoftDeleteAsync((Guid)_orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new(_orderId), CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        _repositoryMock.Verify(
            r => r.SoftDeleteAsync((Guid)_orderId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonExistingOrder_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.SoftDeleteAsync((Guid)_orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(new(_orderId), CancellationToken.None)
        );

        // Assert
        exception.Message.ShouldBe($"Order with id {(Guid)_orderId} not found.");
    }

    [Test]
    public async Task GivenInvalidId_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var invalidOrderId = OrderId.From(Guid.CreateVersion7());
        _repositoryMock
            .Setup(r => r.SoftDeleteAsync((Guid)invalidOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await _handler.Handle(new(invalidOrderId), CancellationToken.None)
        );

        // Assert
        exception.Message.ShouldBe($"Order with id {(Guid)invalidOrderId} not found.");
    }

    [Test]
    public async Task GivenRepositoryThrowsException_WhenHandlingDeleteCommand_ThenShouldPropagateException()
    {
        // Arrange
        _repositoryMock
            .Setup(r => r.SoftDeleteAsync((Guid)_orderId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));

        // Act & Assert
        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await _handler.Handle(new(_orderId), CancellationToken.None)
        );
    }
}
