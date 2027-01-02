using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Catalog.Infrastructure;
using BookWorm.Catalog.Infrastructure.Blob;
using BookWorm.Catalog.UnitTests.Fakers;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Exceptions;
using BookWorm.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Catalog.UnitTests.Features.Books.Update;

public sealed class UpdateBookCommandTests
{
    [Test]
    public async Task GivenValidCommand_WhenHandling_ThenShouldUpdateBook()
    {
        // Arrange
        var bookFaker = new BookFaker();
        var book = bookFaker.Generate(1)[0];

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = "Updated Name",
            Description = "Updated Description",
            Price = 19.99m,
            PriceSale = 9.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7(), Guid.CreateVersion7()],
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Name.ShouldBe("Updated Name");
        book.Description.ShouldBe("Updated Description");
        book.Price.OriginalPrice.ShouldBe(19.99m);
        book.Price.DiscountPrice.ShouldBe(9.99m);
        ((Guid)(CategoryId)book.CategoryId!).ShouldBe(command.CategoryId);
        ((Guid)(PublisherId)book.PublisherId!).ShouldBe(command.PublisherId);
        book.BookAuthors.Select(x => (Guid)x.AuthorId).ShouldBe(command.AuthorIds);
        repository.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenNonExistentBook_WhenHandling_ThenShouldThrowNotFoundException()
    {
        // Arrange
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x =>
                x.GetByIdForUpdateAsync(It.IsAny<Guid>(), true, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Book?)null);

        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        repository.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenIsRemoveImageTrue_WhenHandling_ThenShouldSetImageToNull()
    {
        // Arrange
        var bookFaker = new BookFaker();
        var book = bookFaker.Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            PriceSale = book.Price.DiscountPrice,
            CategoryId = (Guid)(book.CategoryId ?? CategoryId.From(Guid.CreateVersion7())),
            PublisherId = (Guid)(book.PublisherId ?? PublisherId.From(Guid.CreateVersion7())),
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            IsRemoveImage = true,
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBeNull();
    }

    [Test]
    public async Task GivenIsRemoveImageFalseAndNewImage_WhenHandling_ThenShouldUpdateImage()
    {
        // Arrange
        var bookFaker = new BookFaker();
        var book = bookFaker.Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description!,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            PriceSale = book.Price.DiscountPrice,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            ImageUrn = "new-image.jpg",
        }; // Simulating a new image upload

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBe("new-image.jpg");
    }

    [Test]
    public async Task GivenIsRemoveImageFalseAndNoNewImage_WhenHandling_ThenShouldKeepExistingImage()
    {
        // Arrange
        var bookFaker = new BookFaker();
        var book = bookFaker.Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name ?? string.Empty,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            PriceSale = book.Price.DiscountPrice,
            CategoryId = (Guid)(book.CategoryId ?? CategoryId.From(Guid.CreateVersion7())),
            PublisherId = (Guid)(book.PublisherId ?? PublisherId.From(Guid.CreateVersion7())),
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBe("existing-image.jpg");
    }

    [Test]
    public async Task GivenMismatchedExpectedVersion_WhenHandling_ThenShouldThrowDbUpdateConcurrencyException()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.RowVersion = 2;

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name ?? string.Empty,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            CategoryId = (Guid)(book.CategoryId ?? CategoryId.From(Guid.CreateVersion7())),
            PublisherId = (Guid)(book.PublisherId ?? PublisherId.From(Guid.CreateVersion7())),
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            ExpectedVersion = 1,
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act & Assert
        await Should.ThrowAsync<DbUpdateConcurrencyException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        repository.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    public async Task GivenIsRemoveImageTrueWithExistingImage_WhenHandling_ThenShouldSetOldImageUrn()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            IsRemoveImage = true,
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        command.OldImageUrn.ShouldBe("existing-image.jpg");
        book.Image.ShouldBeNull();
    }

    [Test]
    public async Task GivenNewImageWhenHandlingFails_WhenHandling_ThenShouldDeleteOrphanedNewImage()
    {
        // Arrange
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x =>
                x.GetByIdForUpdateAsync(It.IsAny<Guid>(), true, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Book?)null);

        var blobService = new Mock<IBlobService>();
        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
            ImageUrn = "orphaned-new-image.jpg",
        };

        var handler = new UpdateBookHandler(repository.Object, blobService.Object);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        blobService.Verify(
            x => x.DeleteFileAsync("orphaned-new-image.jpg", CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    public async Task GivenStockQuantityAndLowerPrice_WhenHandling_ThenShouldUpdateStockAndPublishPriceChangedEvent()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.Update(
            "Clean Architecture",
            "Updated",
            50.00m,
            null,
            null,
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        BookPriceChangedIntegrationEvent? publishedEvent = null;
        var messageBus = new Mock<IMessageBus>();
        messageBus
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<BookPriceChangedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .Callback<BookPriceChangedIntegrationEvent, DeliveryOptions?>(
                (evt, _) => publishedEvent = evt
            )
            .Returns(ValueTask.CompletedTask);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = "Clean Architecture",
            Description = "Updated",
            Price = 50.00m,
            PriceSale = 35.00m,
            StockQuantity = 0,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
        };

        var handler = new UpdateBookHandler(repository.Object, null, messageBus.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.StockQuantity.ShouldBe(0);
        book.Status.ShouldBe(Status.OutOfStock);
        publishedEvent.ShouldNotBeNull();
        publishedEvent.BookId.ShouldBe((Guid)book.Id);
        publishedEvent.BookName.ShouldBe("Clean Architecture");
        publishedEvent.PreviousPrice.ShouldBe(50.00m);
        publishedEvent.NewPrice.ShouldBe(35.00m);
    }

    [Test]
    public async Task GivenHigherPrice_WhenHandling_ThenShouldNotPublishPriceChangedEvent()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.Update(
            "Clean Architecture",
            "Updated",
            30.00m,
            null,
            null,
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var messageBus = new Mock<IMessageBus>();
        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = "Clean Architecture",
            Description = "Updated",
            Price = 40.00m,
            PriceSale = null,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
        };

        var handler = new UpdateBookHandler(repository.Object, null, messageBus.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        messageBus.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<BookPriceChangedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Never
        );
    }

    [Test]
    public async Task GivenOutOfStockBookRestocked_WhenHandling_ThenShouldPublishRestockedEventsAndMarkAlertsNotified()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.SetStockQuantity(0);

        var alert = new StockAlert(
            book.Id,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow.AddDays(-1)
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var alertRepository = new Mock<IStockAlertRepository>();
        alertRepository
            .Setup(x =>
                x.ListAsync(It.IsAny<ISpecification<StockAlert>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([alert]);

        BookRestockedIntegrationEvent? publishedEvent = null;
        var messageBus = new Mock<IMessageBus>();
        messageBus
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<BookRestockedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .Callback<BookRestockedIntegrationEvent, DeliveryOptions?>(
                (evt, _) => publishedEvent = evt
            )
            .Returns(ValueTask.CompletedTask);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            StockQuantity = 12,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
        };

        var handler = new UpdateBookHandler(
            repository.Object,
            null,
            messageBus.Object,
            alertRepository.Object
        );

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Status.ShouldBe(Status.InStock);
        book.StockQuantity.ShouldBe(12);
        publishedEvent.ShouldNotBeNull();
        publishedEvent.BookId.ShouldBe((Guid)book.Id);
        publishedEvent.StockQuantity.ShouldBe(12);
        publishedEvent.Email.ShouldBe("alice@example.com");
        alert.IsPending.ShouldBeFalse();
    }

    [Test]
    public async Task GivenNewImage_WhenHandlingAndCleanupFail_ThenShouldLogErrorAndRethrowOriginal()
    {
        // Arrange
        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x =>
                x.GetByIdForUpdateAsync(It.IsAny<Guid>(), true, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Book?)null);

        var blobService = new Mock<IBlobService>();
        blobService
            .Setup(x => x.DeleteFileAsync("orphaned-new-image.jpg", CancellationToken.None))
            .ThrowsAsync(new IOException("Blob cleanup error"));

        var logger = new Mock<ILogger<UpdateBookHandler>>();
        var command = new UpdateBookCommand
        {
            Id = Guid.CreateVersion7(),
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = Guid.CreateVersion7(),
            PublisherId = Guid.CreateVersion7(),
            AuthorIds = [Guid.CreateVersion7()],
            ImageUrn = "orphaned-new-image.jpg",
        };

        var handler = new UpdateBookHandler(
            repository.Object,
            blobService.Object,
            logger: logger.Object
        );

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        logger.Verify(
            x =>
                x.Log(
                    LogLevel.Error,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<IOException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }

    [Test]
    public async Task GivenOutboxAndDbContextUnitOfWork_WhenHandling_ThenShouldEnrollAndFlushViaOutbox()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        var dbContext = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().Options
        );

        try
        {
            var repository = new Mock<IBookRepository>();
            repository
                .Setup(x =>
                    x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>())
                )
                .ReturnsAsync(book);
            repository.SetupGet(x => x.UnitOfWork).Returns(dbContext);

            var outbox = new Mock<IDbContextOutbox>();
            outbox
                .Setup(x => x.SaveChangesAndFlushMessagesAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            var command = new UpdateBookCommand
            {
                Id = (Guid)book.Id,
                Name = "Updated With Outbox",
                Description = "Updated Description",
                Price = book.Price.OriginalPrice,
                CategoryId = (Guid)(CategoryId)book.CategoryId!,
                PublisherId = (Guid)(PublisherId)book.PublisherId!,
                AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            };

            var handler = new UpdateBookHandler(repository.Object, outbox: outbox.Object);

            // Act
            await handler.Handle(command, CancellationToken.None);

            // Assert
            outbox.Verify(x => x.Enroll(dbContext), Times.Once);
            outbox.Verify(
                x => x.SaveChangesAndFlushMessagesAsync(It.IsAny<CancellationToken>()),
                Times.Once
            );
        }
        finally
        {
            await dbContext.DisposeAsync();
        }
    }
}
