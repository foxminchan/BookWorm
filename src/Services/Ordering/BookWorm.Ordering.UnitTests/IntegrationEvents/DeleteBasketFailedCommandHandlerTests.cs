using BookWorm.Chassis.EventBus.Idempotency;
using BookWorm.Chassis.Repository;
using BookWorm.Contracts;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Features.Orders.Create;
using BookWorm.Ordering.IntegrationEvents.EventHandlers;
using Microsoft.Extensions.Caching.Distributed;

namespace BookWorm.Ordering.UnitTests.IntegrationEvents;

public sealed class DeleteBasketFailedCommandHandlerTests
{
    private readonly DeleteBasketFailedCommandHandler _handler;
    private readonly Mock<IOrderRepository> _repositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public DeleteBasketFailedCommandHandlerTests()
    {
        _repositoryMock.Setup(x => x.UnitOfWork).Returns(_unitOfWorkMock.Object);

        _handler = new(_repositoryMock.Object);
    }

    [Test]
    public async Task GivenOrderExists_WhenHandling_ThenShouldDeleteOrderAndSave()
    {
        var orderId = Guid.CreateVersion7();
        var command = new DeleteBasketFailedCommand(
            Guid.CreateVersion7(),
            "user@test.com",
            orderId,
            99.99m
        );

        var order = new Order(BuyerId.From(Guid.CreateVersion7()), "Test order", []);

        _repositoryMock
            .Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        _unitOfWorkMock
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await _handler.Handle(command, CancellationToken.None);

        order.IsDeleted.ShouldBeTrue();
        _unitOfWorkMock.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenOrderNotFound_WhenHandling_ThenShouldReturnWithoutSaving()
    {
        var orderId = Guid.CreateVersion7();
        var command = new DeleteBasketFailedCommand(
            Guid.CreateVersion7(),
            "user@test.com",
            orderId,
            50.00m
        );

        _repositoryMock
            .Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        await _handler.Handle(command, CancellationToken.None);

        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenDuplicateCommand_WhenHandling_ThenShouldIgnoreWithoutMutatingOrder()
    {
        var command = new DeleteBasketFailedCommand(
            Guid.CreateVersion7(),
            "user@test.com",
            Guid.CreateVersion7(),
            50.00m
        );

        var guardMock = new Mock<IIntegrationEventIdempotencyGuard>();
        guardMock
            .Setup(x =>
                x.TryAcquireAsync(
                    command.Id,
                    nameof(DeleteBasketFailedCommandHandler),
                    null,
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(false);

        var handler = new DeleteBasketFailedCommandHandler(
            _repositoryMock.Object,
            guardMock.Object
        );

        await handler.Handle(command, CancellationToken.None);

        _repositoryMock.Verify(
            x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWorkMock.Verify(
            x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenCacheConfigured_WhenHandling_ThenShouldClearPendingCheckoutMarker()
    {
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var command = new DeleteBasketFailedCommand(basketId, "user@test.com", orderId, 99.99m);
        var cacheMock = new Mock<IDistributedCache>();

        _repositoryMock
            .Setup(x => x.GetByIdAsync(orderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        var handler = new DeleteBasketFailedCommandHandler(
            _repositoryMock.Object,
            distributedCache: cacheMock.Object
        );

        await handler.Handle(command, CancellationToken.None);

        cacheMock.Verify(
            x =>
                x.RemoveAsync(
                    CreateOrderHandler.PendingCheckoutKey(basketId.ToString()),
                    CancellationToken.None
                ),
            Times.Once
        );
    }
}
