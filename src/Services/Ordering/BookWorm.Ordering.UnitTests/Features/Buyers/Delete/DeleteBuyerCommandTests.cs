using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Buyers.Delete;
using Mediator;

namespace BookWorm.Ordering.UnitTests.Features.Buyers.Delete;

public sealed class DeleteBuyerCommandTests
{
    private readonly BuyerId _buyerId;
    private readonly DeleteBuyerHandler _handler;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<IBuyerRepository> _repositoryMock;

    public DeleteBuyerCommandTests()
    {
        var buyer = BookWormFixtureFactory.Create(new OrderingCustomization()).Create<Buyer>();
        _buyerId = buyer.Id;

        _repositoryMock = new();
        _repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _orderRepositoryMock = new();
        _orderRepositoryMock
            .Setup(x =>
                x.AnyAsync(It.IsAny<ISpecification<Order>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(false);

        _handler = new(_repositoryMock.Object, _orderRepositoryMock.Object);
    }

    [Test]
    public async Task GivenExistingBuyer_WhenHandlingDeleteCommand_ThenShouldCallDeleteByIdAsync()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.DeleteByIdAsync((Guid)_buyerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(new(_buyerId), CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        _repositoryMock.Verify(
            x => x.DeleteByIdAsync((Guid)_buyerId, It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonExistingBuyer_WhenHandlingDeleteCommand_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var nonExistingId = BuyerId.From(Guid.CreateVersion7());
        _repositoryMock
            .Setup(x => x.DeleteByIdAsync((Guid)nonExistingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var act = async () => await _handler.Handle(new(nonExistingId), CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<NotFoundException>();
        exception.Message.ShouldBe($"Buyer with id {(Guid)nonExistingId} not found.");
    }

    [Test]
    public async Task GivenBuyerWithExistingOrders_WhenHandlingDeleteCommand_ThenShouldThrowInvalidOperationException()
    {
        // Arrange
        _orderRepositoryMock
            .Setup(x =>
                x.AnyAsync(It.IsAny<ISpecification<Order>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(true);

        // Act
        var act = async () => await _handler.Handle(new(_buyerId), CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe(
            $"Buyer with id {(Guid)_buyerId} cannot be deleted because they have existing orders."
        );
        _repositoryMock.Verify(
            x => x.DeleteByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
