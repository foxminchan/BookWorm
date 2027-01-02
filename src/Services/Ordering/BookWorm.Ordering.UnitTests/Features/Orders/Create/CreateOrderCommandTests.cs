using System.Reflection;
using System.Security.Claims;
using BookWorm.Basket.Grpc.Services;
using BookWorm.Catalog.Grpc.Services;
using BookWorm.Ordering.Domain.AggregatesModel.BuyerAggregate;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Extensions;
using BookWorm.Ordering.Features.Orders.Create;
using BookWorm.Ordering.Grpc.Services.Basket;
using BookWorm.Ordering.Grpc.Services.Book;
using BookWorm.SharedKernel.SeedWork;
using Microsoft.Extensions.Logging;
using ZiggyCreatures.Caching.Fusion.Locking.Distributed;

namespace BookWorm.Ordering.UnitTests.Features.Orders.Create;

internal sealed class CreateOrderCommandTests
{
    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenUnauthenticatedUser_WhenHandlingCreateOrder_ThenShouldThrowUnauthorizedException(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command
    )
    {
        // Arrange
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null!);

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<UnauthorizedAccessException>();
        exception.Message.ShouldBe("User is not authenticated.");

        repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenValidCommand_WhenOrderIsAlreadyLocked_ThenShouldThrowConcurrencyException(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command,
        Guid userId
    )
    {
        // Arrange
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId.ToString()));

        distributedLockerMock
            .Setup(x =>
                x.AcquireLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((object?)null);

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Another request is already creating an order.");
        distributedLockerMock.Verify(
            x =>
                x.ReleaseLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<object?>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenValidCommand_WhenCreatingOrder_ThenShouldReturnOrderId(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command,
        Buyer buyer,
        Guid userIdGuid,
        Guid orderIdGuid,
        Guid bookId1,
        Guid bookId2
    )
    {
        // Arrange
        var userId = userIdGuid.ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));

        buyerRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(buyer);

        var basketResponse = new GetBasketResponse
        {
            Id = userId,
            Items =
            {
                new Item { Id = bookId1.ToString(), Quantity = 2 },
                new Item { Id = bookId2.ToString(), Quantity = 1 },
            },
        };
        var booksResponse = new GetBooksResponse
        {
            Books =
            {
                new GetBookResponse
                {
                    Id = bookId1.ToString(),
                    Name = "Book 1",
                    Price = 10.99m,
                    Status = BookStatus.InStock,
                },
                new GetBookResponse
                {
                    Id = bookId2.ToString(),
                    Name = "Book 2",
                    Price = 15.50m,
                    Status = BookStatus.InStock,
                },
            },
        };
        basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(basketResponse);
        bookServiceMock
            .Setup(x =>
                x.GetBooksByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(booksResponse);

        var expectedOrder = new Order(
            userId.ToBuyerId(),
            null,
            [new(BookId.From(bookId1), 2, 10.99m)]
        );
        typeof(Entity<OrderId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(expectedOrder, OrderId.From(orderIdGuid));

        var lockHandle = new object();
        distributedLockerMock
            .Setup(x =>
                x.AcquireLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(lockHandle);

        repositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedOrder);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        using var cts = new CancellationTokenSource();
        var result = await handler.Handle(command, cts.Token);

        // Assert
        var success = result.ShouldBeOfType<CreateOrderResult.Success>();
        success.OrderId.ShouldBe(expectedOrder.Id);
        repositoryMock.Verify(
            x =>
                x.AddAsync(
                    It.Is<Order>(o => o.BuyerId == userId.ToBuyerId()),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
        distributedLockerMock.Verify(
            x =>
                x.ReleaseLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    lockHandle,
                    It.IsAny<ILogger>(),
                    CancellationToken.None
                ),
            Times.Once
        );
        bookServiceMock.Verify(
            x =>
                x.GetBooksByIdsAsync(
                    It.Is<IEnumerable<string>>(ids => ids.Count() == 2),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenMissingBuyer_WhenCreatingOrder_ThenShouldReturnBuyerNotFoundError(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command,
        Guid userIdGuid
    )
    {
        // Arrange
        var userId = userIdGuid.ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));

        distributedLockerMock
            .Setup(x =>
                x.AcquireLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new object());

        buyerRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Buyer?)null);

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var error = result.ShouldBeOfType<CreateOrderResult.BuyerNotFoundError>();
        error.BuyerId.ShouldBe(userId);
        repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenEmptyBasket_WhenCreatingOrder_ThenShouldReturnEmptyBasketError(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command,
        Buyer buyer,
        Guid userIdGuid
    )
    {
        // Arrange
        var userId = userIdGuid.ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));

        buyerRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(buyer);

        distributedLockerMock
            .Setup(x =>
                x.AcquireLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new object());

        basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetBasketResponse { Id = userId });

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var error = result.ShouldBeOfType<CreateOrderResult.EmptyBasketError>();
        error.Message.ShouldBe("Cannot create an order from an empty basket.");
        repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenMissingBook_WhenCreatingOrder_ThenShouldReturnBookNotFoundError(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command,
        Buyer buyer,
        Guid userIdGuid,
        Guid bookIdGuid
    )
    {
        // Arrange
        var userId = userIdGuid.ToString();
        var bookId = bookIdGuid.ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));

        buyerRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(buyer);

        distributedLockerMock
            .Setup(x =>
                x.AcquireLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new object());

        basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new GetBasketResponse
                {
                    Id = userId,
                    Items =
                    {
                        new Item { Id = bookId, Quantity = 1 },
                    },
                }
            );

        bookServiceMock
            .Setup(x =>
                x.GetBooksByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(new GetBooksResponse());

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var error = result.ShouldBeOfType<CreateOrderResult.BookNotFoundError>();
        error.BookId.ShouldBe(bookId);
        repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [OrderingAutoDataSource]
    internal async Task GivenOutOfStockBook_WhenCreatingOrder_ThenShouldReturnBookUnavailableError(
        [Frozen] Mock<IOrderRepository> repositoryMock,
        [Frozen] Mock<IBuyerRepository> buyerRepositoryMock,
        [Frozen] Mock<IFusionCacheDistributedLocker> distributedLockerMock,
        [Frozen] Mock<IBasketService> basketServiceMock,
        [Frozen] Mock<IBookService> bookServiceMock,
        [Frozen] Mock<ILogger<CreateOrderHandler>> loggerMock,
        Mock<ClaimsPrincipal> claimsPrincipalMock,
        CreateOrderCommand command,
        Buyer buyer,
        Guid userIdGuid,
        Guid bookIdGuid
    )
    {
        // Arrange
        var userId = userIdGuid.ToString();
        var bookId = bookIdGuid.ToString();
        claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns(new Claim(ClaimTypes.NameIdentifier, userId));

        buyerRepositoryMock
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(buyer);

        distributedLockerMock
            .Setup(x =>
                x.AcquireLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan>(),
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new object());

        basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new GetBasketResponse
                {
                    Id = userId,
                    Items =
                    {
                        new Item { Id = bookId, Quantity = 1 },
                    },
                }
            );

        bookServiceMock
            .Setup(x =>
                x.GetBooksByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                new GetBooksResponse
                {
                    Books =
                    {
                        new GetBookResponse
                        {
                            Id = bookId,
                            Name = "Out of Stock Book",
                            Price = 10.99m,
                            Status = BookStatus.OutOfStock,
                        },
                    },
                }
            );

        var handler = new CreateOrderHandler(
            repositoryMock.Object,
            buyerRepositoryMock.Object,
            claimsPrincipalMock.Object,
            distributedLockerMock.Object,
            loggerMock.Object,
            basketServiceMock.Object,
            bookServiceMock.Object
        );

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        var error = result.ShouldBeOfType<CreateOrderResult.BookUnavailableError>();
        error.BookId.ShouldBe(bookId);
        error.Status.ShouldBe(BookStatus.OutOfStock);
        repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
