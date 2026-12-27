using System.Security.Claims;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.Exceptions;
using BookWorm.Catalog.Features.Books.StockAlerts;
using BookWorm.Catalog.Features.Books.StockAlerts.GetStatus;
using BookWorm.Catalog.Features.Books.StockAlerts.Subscribe;
using BookWorm.Catalog.Features.Books.StockAlerts.Unsubscribe;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Exceptions;
using BookWorm.Contracts;
using Microsoft.Identity.Web;
using Wolverine;

namespace BookWorm.Catalog.UnitTests.Features.Books.StockAlerts;

public sealed class StockAlertHandlersTests
{
    private readonly Mock<IBookRepository> _bookRepository = new();
    private readonly Mock<IStockAlertRepository> _alertRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly TimeProvider _timeProvider = TimeProvider.System;
    private readonly BookId _bookId = BookId.From(Guid.CreateVersion7());

    public StockAlertHandlersTests()
    {
        _alertRepository.Setup(x => x.UnitOfWork).Returns(_unitOfWork.Object);
        _unitOfWork
            .Setup(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private static ClaimsPrincipal CreatePrincipal(
        string userId = "user-1",
        string? name = "Alice Smith",
        string? email = "alice@example.com"
    )
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
        if (name is not null)
        {
            claims.Add(new(ClaimConstants.Name, name));
        }

        if (email is not null)
        {
            claims.Add(new(ClaimTypes.Email, email));
        }

        return new(new ClaimsIdentity(claims, "test"));
    }

    [Test]
    public async Task GivenOutOfStockBook_WhenSubscribing_ThenShouldAddAlertAndSave()
    {
        _bookRepository
            .Setup(x => x.GetSummaryByIdAsync((Guid)_bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new BookSummary(_bookId, "Clean Architecture", 30m, null, Status.OutOfStock)
            );
        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((StockAlert?)null);

        var handler = new SubscribeStockAlertHandler(
            _bookRepository.Object,
            _alertRepository.Object,
            CreatePrincipal(),
            _timeProvider
        );

        await handler.Handle(new SubscribeStockAlertCommand(_bookId), CancellationToken.None);

        _alertRepository.Verify(
            x =>
                x.AddAsync(
                    It.Is<StockAlert>(a =>
                        a.BookId == _bookId
                        && a.UserId == "user-1"
                        && a.Email == "alice@example.com"
                        && a.IsPending
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _unitOfWork.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenInStockBook_WhenSubscribing_ThenShouldThrowDomainException()
    {
        _bookRepository
            .Setup(x => x.GetSummaryByIdAsync((Guid)_bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new BookSummary(_bookId, "Clean Architecture", 30m, null, Status.InStock)
            );

        var handler = new SubscribeStockAlertHandler(
            _bookRepository.Object,
            _alertRepository.Object,
            CreatePrincipal(),
            _timeProvider
        );

        await Should.ThrowAsync<CatalogDomainException>(async () =>
            await handler.Handle(new SubscribeStockAlertCommand(_bookId), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenMissingBook_WhenSubscribing_ThenShouldThrowNotFoundException()
    {
        _bookRepository
            .Setup(x => x.GetSummaryByIdAsync((Guid)_bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((BookSummary?)null);

        var handler = new SubscribeStockAlertHandler(
            _bookRepository.Object,
            _alertRepository.Object,
            CreatePrincipal(),
            _timeProvider
        );

        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(new SubscribeStockAlertCommand(_bookId), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenExistingPendingAlert_WhenSubscribing_ThenShouldNoOp()
    {
        var existing = new StockAlert(
            _bookId,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow
        );

        _bookRepository
            .Setup(x => x.GetSummaryByIdAsync((Guid)_bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new BookSummary(_bookId, "Clean Architecture", 30m, null, Status.OutOfStock)
            );
        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(existing);

        var handler = new SubscribeStockAlertHandler(
            _bookRepository.Object,
            _alertRepository.Object,
            CreatePrincipal(),
            _timeProvider
        );

        await handler.Handle(new SubscribeStockAlertCommand(_bookId), CancellationToken.None);

        _alertRepository.Verify(
            x => x.AddAsync(It.IsAny<StockAlert>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
        _unitOfWork.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GivenPreviouslyNotifiedAlert_WhenSubscribing_ThenShouldReactivateAndSave()
    {
        var existing = new StockAlert(
            _bookId,
            "user-1",
            "Old Name",
            "old@example.com",
            DateTime.UtcNow.AddDays(-2)
        );
        existing.MarkNotified(DateTime.UtcNow.AddDays(-1));

        _bookRepository
            .Setup(x => x.GetSummaryByIdAsync((Guid)_bookId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new BookSummary(_bookId, "Clean Architecture", 30m, null, Status.OutOfStock)
            );
        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(existing);

        var handler = new SubscribeStockAlertHandler(
            _bookRepository.Object,
            _alertRepository.Object,
            CreatePrincipal(),
            _timeProvider
        );

        await handler.Handle(new SubscribeStockAlertCommand(_bookId), CancellationToken.None);

        existing.IsPending.ShouldBeTrue();
        existing.Email.ShouldBe("alice@example.com");
        existing.FullName.ShouldBe("Alice Smith");
        _unitOfWork.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenExistingAlert_WhenUnsubscribing_ThenShouldRemoveAndSave()
    {
        var existing = new StockAlert(
            _bookId,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow
        );

        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(existing);

        var handler = new UnsubscribeStockAlertHandler(_alertRepository.Object, CreatePrincipal());

        await handler.Handle(new UnsubscribeStockAlertCommand(_bookId), CancellationToken.None);

        _alertRepository.Verify(x => x.Remove(existing), Times.Once);
        _unitOfWork.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task GivenNoAlert_WhenUnsubscribing_ThenShouldNoOp()
    {
        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync((StockAlert?)null);

        var handler = new UnsubscribeStockAlertHandler(_alertRepository.Object, CreatePrincipal());

        await handler.Handle(new UnsubscribeStockAlertCommand(_bookId), CancellationToken.None);

        _alertRepository.Verify(x => x.Remove(It.IsAny<StockAlert>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveEntitiesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task GivenPendingAlert_WhenGettingStatus_ThenShouldReturnSubscribedTrue()
    {
        var existing = new StockAlert(
            _bookId,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow
        );

        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(existing);

        var handler = new GetStockAlertStatusHandler(_alertRepository.Object, CreatePrincipal());

        var result = await handler.Handle(
            new GetStockAlertStatusQuery(_bookId),
            CancellationToken.None
        );

        result.IsSubscribed.ShouldBeTrue();
    }

    [Test]
    public async Task GivenNotifiedAlert_WhenGettingStatus_ThenShouldReturnSubscribedFalse()
    {
        var existing = new StockAlert(
            _bookId,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow.AddDays(-2)
        );
        existing.MarkNotified(DateTime.UtcNow.AddDays(-1));

        _alertRepository
            .Setup(x =>
                x.FirstOrDefaultAsync(
                    It.IsAny<ISpecification<StockAlert>>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(existing);

        var handler = new GetStockAlertStatusHandler(_alertRepository.Object, CreatePrincipal());

        var result = await handler.Handle(
            new GetStockAlertStatusQuery(_bookId),
            CancellationToken.None
        );

        result.IsSubscribed.ShouldBeFalse();
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task GivenMissingEmailClaim_WhenSubscribing_ThenShouldThrowDomainException(
        string? email
    )
    {
        var handler = new SubscribeStockAlertHandler(
            _bookRepository.Object,
            _alertRepository.Object,
            CreatePrincipal(email: email),
            _timeProvider
        );

        await Should.ThrowAsync<CatalogDomainException>(async () =>
            await handler.Handle(new SubscribeStockAlertCommand(_bookId), CancellationToken.None)
        );
    }

    [Test]
    public async Task GivenNoPendingAlerts_WhenPublishingRestocked_ThenShouldNotPublish()
    {
        var book = new Book();
        var messageBus = new Mock<IMessageBus>();

        _alertRepository
            .Setup(x =>
                x.ListAsync(It.IsAny<ISpecification<StockAlert>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([]);

        await StockAlertPublisher.PublishRestockedAsync(
            book,
            _alertRepository.Object,
            messageBus.Object,
            _timeProvider,
            CancellationToken.None
        );

        messageBus.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<BookRestockedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions?>()
                ),
            Times.Never
        );
    }
}
