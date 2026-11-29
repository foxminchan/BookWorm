using System.Reflection;
using System.Security.Claims;
using BookWorm.Basket.Grpc.Services;
using BookWorm.Catalog.Grpc.Services;
using BookWorm.Ordering.Domain.AggregatesModel.OrderAggregate;
using BookWorm.Ordering.Domain.Exceptions;
using BookWorm.Ordering.Extensions;
using BookWorm.Ordering.Features.Orders.Create;
using BookWorm.Ordering.Grpc.Services.Basket;
using BookWorm.Ordering.Grpc.Services.Book;
using BookWorm.SharedKernel.SeedWork;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using ZiggyCreatures.Caching.Fusion.Locking.Distributed;

namespace BookWorm.Ordering.UnitTests.Features.Orders.Create;

public sealed class CreateOrderCommandTests
{
    private readonly Mock<IBasketService> _basketServiceMock;
    private readonly Mock<IBookService> _bookServiceMock;
    private readonly Mock<ClaimsPrincipal> _claimsPrincipalMock;
    private readonly CreateOrderCommand _command;
    private readonly Mock<IDistributedCache> _distributedCacheMock;
    private readonly Mock<IFusionCacheDistributedLocker> _distributedLockerMock;
    private readonly CreateOrderHandler _handler;
    private readonly Mock<IOrderRepository> _repositoryMock;
    private readonly string _userId;

    public CreateOrderCommandTests()
    {
        _userId = Guid.CreateVersion7().ToString();
        _repositoryMock = new();
        _claimsPrincipalMock = new();
        _distributedCacheMock = new();
        _distributedLockerMock = new();
        _basketServiceMock = new();
        _bookServiceMock = new();

        var claim = new Claim(ClaimTypes.NameIdentifier, _userId);
        _claimsPrincipalMock.Setup(x => x.FindFirst(ClaimTypes.NameIdentifier)).Returns(claim);

        SetupDefaultBasketAndBookServices();

        _handler = new(
            _repositoryMock.Object,
            _claimsPrincipalMock.Object,
            _distributedLockerMock.Object,
            Mock.Of<ILogger<CreateOrderHandler>>(),
            _basketServiceMock.Object,
            _bookServiceMock.Object,
            _distributedCacheMock.Object
        );

        _command = new();
    }

    [Test]
    public async Task GivenUnauthenticatedUser_WhenHandlingCreateOrder_ThenShouldThrowUnauthorizedException()
    {
        // Arrange
        _claimsPrincipalMock
            .Setup(x => x.FindFirst(ClaimTypes.NameIdentifier))
            .Returns((Claim?)null!);

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<UnauthorizedAccessException>();
        exception.Message.ShouldBe("User is not authenticated.");

        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenOrderIsAlreadyLocked_ThenShouldThrowConcurrencyException()
    {
        // Arrange
        _distributedLockerMock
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

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("Other process is already creating an order");
    }

    [Test]
    public async Task GivenValidCommand_WhenCreatingOrder_ThenShouldReturnOrderId()
    {
        // Arrange
        var expectedOrder = new Order(
            _userId.ToBuyerId(),
            null,
            [new(Guid.CreateVersion7(), 2, 10.99m)]
        );
        typeof(Entity<OrderId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(expectedOrder, OrderId.From(Guid.CreateVersion7()));
        var lockHandle = new object();

        _distributedLockerMock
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

        _repositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedOrder);

        _repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _handler.Handle(_command, CancellationToken.None);

        // Assert
        result.ShouldBe(expectedOrder.Id);
        _repositoryMock.Verify(
            x =>
                x.AddAsync(
                    It.Is<Order>(o => o.BuyerId == _userId.ToBuyerId()),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
        _distributedLockerMock.Verify(
            x =>
                x.ReleaseLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    lockHandle,
                    It.IsAny<ILogger>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        _bookServiceMock.Verify(
            x =>
                x.GetBooksByIdsAsync(
                    It.Is<IEnumerable<string>>(ids => ids.Count() == 2),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenEmptyBasket_WhenCreatingOrder_ThenShouldThrowOrderingDomainException()
    {
        // Arrange
        var lockHandle = new object();

        _distributedLockerMock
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

        _basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GetBasketResponse());

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<OrderingDomainException>();
        exception.Message.ShouldBe("Cannot create an order from an empty basket.");
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenOutOfStockBook_WhenCreatingOrder_ThenShouldThrowOrderingDomainException()
    {
        // Arrange
        var lockHandle = new object();
        var bookId = Guid.CreateVersion7().ToString();

        _distributedLockerMock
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

        _basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new GetBasketResponse
                {
                    Id = Guid.CreateVersion7().ToString(),
                    Items =
                    {
                        new Item { Id = bookId, Quantity = 1 },
                    },
                }
            );

        _bookServiceMock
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

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<OrderingDomainException>();
        exception.Message.ShouldBe($"Book '{bookId}' is out of stock.");
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenNullBookPrice_WhenCreatingOrder_ThenShouldThrowOrderingDomainException()
    {
        // Arrange
        var lockHandle = new object();
        var bookId = Guid.CreateVersion7().ToString();

        SetupLockAcquisition(lockHandle);
        SetupSingleItemBasketAndBook(
            bookId,
            new()
            {
                Id = bookId,
                Name = "Unpriced Book",
                Price = null,
                PriceSale = null,
                Status = BookStatus.InStock,
            }
        );

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<OrderingDomainException>();
        exception.Message.ShouldBe($"Book '{bookId}' has an invalid price.");
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [Arguments(0)]
    [Arguments(-5.50)]
    public async Task GivenNonPositiveBookPrice_WhenCreatingOrder_ThenShouldThrowOrderingDomainException(
        double invalidPrice
    )
    {
        // Arrange
        var lockHandle = new object();
        var bookId = Guid.CreateVersion7().ToString();

        SetupLockAcquisition(lockHandle);
        SetupSingleItemBasketAndBook(
            bookId,
            new()
            {
                Id = bookId,
                Name = "Zero Price Book",
                Price = (decimal)invalidPrice,
                Status = BookStatus.InStock,
            }
        );

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<OrderingDomainException>();
        exception.Message.ShouldBe($"Book '{bookId}' has an invalid price.");
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenCancelledRequestToken_WhenReleasingLockInFinally_ThenShouldUseCancellationTokenNone()
    {
        // Arrange
        var lockHandle = new object();
        using var cts = new CancellationTokenSource();
        var token = cts.Token;

        SetupLockAcquisition(lockHandle);

        _basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .Callback(cts.Cancel)
            .ThrowsAsync(new OperationCanceledException(token));

        // Act
        var act = async () => await _handler.Handle(_command, token);

        // Assert
        await act.ShouldThrowAsync<OperationCanceledException>();
        _distributedLockerMock.Verify(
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
    }

    [Test]
    public async Task GivenPendingCheckoutMarkerExists_WhenCreatingOrder_ThenShouldThrowInvalidOperationExceptionAndReleaseLock()
    {
        // Arrange
        var lockHandle = new object();
        var expectedKey = CreateOrderHandler.PendingCheckoutKey(_userId);

        SetupLockAcquisition(lockHandle);

        _distributedCacheMock
            .Setup(x => x.GetAsync(expectedKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.CreateVersion7().ToByteArray());

        // Act
        var act = async () => await _handler.Handle(_command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<InvalidOperationException>();
        exception.Message.ShouldBe("A previous checkout is still being processed.");
        _basketServiceMock.Verify(x => x.GetBasket(It.IsAny<CancellationToken>()), Times.Never);
        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _distributedLockerMock.Verify(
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
    }

    [Test]
    public async Task GivenValidCommand_WhenCreatingOrder_ThenShouldSetPendingCheckoutMarkerBeforeReleasingLock()
    {
        // Arrange
        var expectedOrder = new Order(
            _userId.ToBuyerId(),
            null,
            [new(Guid.CreateVersion7(), 2, 10.99m)]
        );
        typeof(Entity<OrderId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(expectedOrder, OrderId.From(Guid.CreateVersion7()));
        var lockHandle = new object();
        var expectedKey = CreateOrderHandler.PendingCheckoutKey(_userId);
        List<string> callOrder = [];

        SetupLockAcquisition(lockHandle);

        _repositoryMock
            .Setup(x => x.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedOrder);

        _repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _distributedCacheMock
            .Setup(x =>
                x.SetAsync(
                    expectedKey,
                    It.IsAny<byte[]>(),
                    It.IsAny<DistributedCacheEntryOptions>(),
                    CancellationToken.None
                )
            )
            .Callback(() => callOrder.Add("set-pending"))
            .Returns(Task.CompletedTask);

        _distributedLockerMock
            .Setup(x =>
                x.ReleaseLockAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    lockHandle,
                    It.IsAny<ILogger>(),
                    CancellationToken.None
                )
            )
            .Callback(() => callOrder.Add("release-lock"))
            .Returns(ValueTask.CompletedTask);

        // Act
        await _handler.Handle(_command, CancellationToken.None);

        // Assert
        callOrder.ShouldBe(["set-pending", "release-lock"]);
    }

    private void SetupLockAcquisition(object lockHandle)
    {
        _distributedLockerMock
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
    }

    private void SetupSingleItemBasketAndBook(string bookId, GetBookResponse book)
    {
        _basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new GetBasketResponse
                {
                    Id = Guid.CreateVersion7().ToString(),
                    Items =
                    {
                        new Item { Id = bookId, Quantity = 1 },
                    },
                }
            );

        _bookServiceMock
            .Setup(x =>
                x.GetBooksByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(new GetBooksResponse { Books = { book } });
    }

    private void SetupDefaultBasketAndBookServices()
    {
        var basketResponse = new GetBasketResponse
        {
            Id = Guid.CreateVersion7().ToString(),
            Items =
            {
                new Item { Id = Guid.CreateVersion7().ToString(), Quantity = 2 },
                new Item { Id = Guid.CreateVersion7().ToString(), Quantity = 1 },
            },
        };

        var booksResponse = new GetBooksResponse
        {
            Books =
            {
                new GetBookResponse
                {
                    Id = basketResponse.Items[0].Id,
                    Name = "Book 1",
                    Price = 10.99m,
                },
                new GetBookResponse
                {
                    Id = basketResponse.Items[1].Id,
                    Name = "Book 2",
                    Price = 15.50m,
                },
            },
        };

        _basketServiceMock
            .Setup(x => x.GetBasket(It.IsAny<CancellationToken>()))
            .ReturnsAsync(basketResponse);

        _bookServiceMock
            .Setup(x =>
                x.GetBooksByIdsAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(booksResponse);
    }
}
