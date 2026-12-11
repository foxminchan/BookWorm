using BookWorm.Chassis.Exceptions;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Features.Buyers.Delete;
using BookWorm.Ordering.UnitTests.Fakers;
using Mediator;

namespace BookWorm.Ordering.UnitTests.Features.Buyers.Delete;

public sealed class DeleteBuyerCommandTests
{
    private readonly BuyerId _buyerId;
    private readonly DeleteBuyerHandler _handler;
    private readonly Mock<IBuyerRepository> _repositoryMock;

    public DeleteBuyerCommandTests()
    {
        var buyer = new BuyerFaker().Generate()[0];
        _buyerId = buyer.Id;

        _repositoryMock = new();
        _repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _handler = new(_repositoryMock.Object);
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
}
