using System.Net;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Contracts;
using BookWorm.Rating.Domain.AggregatesModel.VerifiedPurchaseAggregate;
using BookWorm.Rating.Domain.ValueObjects;
using BookWorm.Rating.IntegrationEvents.EventHandlers;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookWorm.Rating.UnitTests.IntegrationEvents;

public sealed class OrderStatusChangedToCompleteIntegrationEventHandlerTests
{
    private readonly OrderStatusChangedToCompleteIntegrationEventHandler _handler;
    private readonly Mock<IVerifiedPurchaseRepository> _repositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;

    public OrderStatusChangedToCompleteIntegrationEventHandlerTests()
    {
        _unitOfWorkMock = new();
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _repositoryMock = new();
        _repositoryMock.Setup(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);

        Mock<ILogger<OrderStatusChangedToCompleteIntegrationEventHandler>> loggerMock = new();
        loggerMock.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);
        _handler = new(_repositoryMock.Object, loggerMock.Object);
    }

    [Test]
    public async Task GivenOrderWithItems_WhenHandling_ThenShouldAddDistinctVerifiedPurchases()
    {
        // Arrange
        var orderId = Guid.CreateVersion7();
        var userId = Guid.CreateVersion7();
        var firstBookId = Guid.CreateVersion7();
        var secondBookId = Guid.CreateVersion7();
        var itemsJson = OrderLineItemSerializer.Serialize([
            new(firstBookId, 1),
            new(firstBookId, 2),
            new(secondBookId, 1),
        ]);
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            orderId,
            userId,
            "Jane Doe",
            "jane@example.com",
            49.99m,
            itemsJson
        );

        _repositoryMock
            .Setup(x =>
                x.ExistsAsync(
                    It.IsAny<BookId>(),
                    UserId.From(userId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        // Act
        await _handler.Handle(@event, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x =>
                x.AddAsync(
                    It.Is<VerifiedPurchase>(p =>
                        p.BookId == BookId.From(firstBookId)
                        && p.UserId == UserId.From(userId)
                        && p.OrderId == OrderId.From(orderId)
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _repositoryMock.Verify(
            x =>
                x.AddAsync(
                    It.Is<VerifiedPurchase>(p =>
                        p.BookId == BookId.From(secondBookId)
                        && p.UserId == UserId.From(userId)
                        && p.OrderId == OrderId.From(orderId)
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _unitOfWorkMock.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenExistingVerifiedPurchase_WhenHandling_ThenShouldSkipDuplicateAndNotSave()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var bookId = Guid.CreateVersion7();
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            Guid.CreateVersion7(),
            userId,
            "Jane Doe",
            "jane@example.com",
            29.99m,
            OrderLineItemSerializer.Serialize([new(bookId, 1)])
        );

        _repositoryMock
            .Setup(x =>
                x.ExistsAsync(
                    BookId.From(bookId),
                    UserId.From(userId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(true);

        // Act
        await _handler.Handle(@event, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<VerifiedPurchase>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenEmptyItemsJson_WhenHandling_ThenShouldReturnWithoutSaving()
    {
        // Arrange
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Jane Doe",
            "jane@example.com",
            29.99m
        );

        // Act
        await _handler.Handle(@event, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<VerifiedPurchase>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenEmptyUserId_WhenHandling_ThenShouldReturnWithoutSaving()
    {
        // Arrange
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            Guid.CreateVersion7(),
            Guid.Empty,
            "Jane Doe",
            "jane@example.com",
            29.99m,
            OrderLineItemSerializer.Serialize([new(Guid.CreateVersion7(), 1)])
        );

        // Act
        await _handler.Handle(@event, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<VerifiedPurchase>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenEmptyItemsArrayJson_WhenHandling_ThenShouldReturnWithoutSaving()
    {
        // Arrange
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Jane Doe",
            "jane@example.com",
            29.99m,
            "[]"
        );

        // Act
        await _handler.Handle(@event, CancellationToken.None);

        // Assert
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<VerifiedPurchase>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenCosmosConflictOnSave_WhenHandling_ThenShouldSwallowConflict()
    {
        // Arrange
        var userId = Guid.CreateVersion7();
        var bookId = Guid.CreateVersion7();
        var @event = new OrderStatusChangedToCompleteIntegrationEvent(
            Guid.CreateVersion7(),
            userId,
            "Jane Doe",
            "jane@example.com",
            29.99m,
            OrderLineItemSerializer.Serialize([new(bookId, 1)])
        );

        _repositoryMock
            .Setup(x =>
                x.ExistsAsync(
                    BookId.From(bookId),
                    UserId.From(userId),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);
        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new DbUpdateException(
                    "Conflict",
                    new CosmosException("Conflict", HttpStatusCode.Conflict, 0, "activity-id", 0)
                )
            );

        // Act & Assert
        await _handler.Handle(@event, CancellationToken.None);
    }
}
