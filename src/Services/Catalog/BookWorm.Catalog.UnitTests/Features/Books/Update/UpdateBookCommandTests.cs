using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.StockAlertAggregate;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Catalog.Infrastructure;
using BookWorm.Catalog.Infrastructure.Blob;
using BookWorm.Chassis.Data.Specification;
using BookWorm.Chassis.Exceptions;
using BookWorm.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Catalog.UnitTests.Features.Books.Update;

internal sealed class UpdateBookCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCommand_WhenHandling_ThenShouldUpdateBook(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Book book,
        Guid categoryId,
        Guid publisherId,
        Guid authorId1,
        Guid authorId2
    )
    {
        // Arrange
        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = "Updated Name",
            Description = "Updated Description",
            Price = 19.99m,
            PriceSale = 9.99m,
            CategoryId = categoryId,
            PublisherId = publisherId,
            AuthorIds = [authorId1, authorId2],
        };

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
        repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenNonExistentBook_WhenHandling_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Guid bookId,
        Guid categoryId,
        Guid publisherId,
        Guid authorId
    )
    {
        // Arrange
        repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync(It.IsAny<Guid>(), true, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Book?)null);

        var command = new UpdateBookCommand
        {
            Id = bookId,
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = categoryId,
            PublisherId = publisherId,
            AuthorIds = [authorId],
        };

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenIsRemoveImageTrue_WhenHandling_ThenShouldSetImageToNull(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Book book
    )
    {
        // Arrange
        book.Update(
            book.Name!,
            book.Description,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            (CategoryId)book.CategoryId!,
            (PublisherId)book.PublisherId!,
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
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
            IsRemoveImage = true,
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBeNull();
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenIsRemoveImageFalseAndNewImage_WhenHandling_ThenShouldUpdateImage(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Book book
    )
    {
        // Arrange
        book.Update(
            book.Name!,
            book.Description!,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            (CategoryId)book.CategoryId!,
            (PublisherId)book.PublisherId!,
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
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
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBe("new-image.jpg");
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenIsRemoveImageFalseAndNoNewImage_WhenHandling_ThenShouldKeepExistingImage(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Book book
    )
    {
        // Arrange
        book.Update(
            book.Name!,
            book.Description,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            (CategoryId)book.CategoryId!,
            (PublisherId)book.PublisherId!,
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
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
        };

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBe("existing-image.jpg");
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenMismatchedExpectedVersion_WhenHandling_ThenShouldThrowDbUpdateConcurrencyException(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Book book
    )
    {
        // Arrange
        book.RowVersion = 2;

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price.OriginalPrice,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            ExpectedVersion = 1,
        };

        // Act & Assert
        await Should.ThrowAsync<DbUpdateConcurrencyException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        repositoryMock.Verify(
            x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenIsRemoveImageTrueWithExistingImage_WhenHandling_ThenShouldSetOldImageUrn(
        [Frozen] Mock<IBookRepository> repositoryMock,
        UpdateBookHandler handler,
        Book book
    )
    {
        // Arrange
        book.Update(
            book.Name!,
            book.Description,
            book.Price.OriginalPrice,
            book.Price.DiscountPrice,
            "existing-image.jpg",
            (CategoryId)book.CategoryId!,
            (PublisherId)book.PublisherId!,
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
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

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        command.OldImageUrn.ShouldBe("existing-image.jpg");
        book.Image.ShouldBeNull();
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenNewImageWhenHandlingFails_WhenHandling_ThenShouldDeleteOrphanedNewImage(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IBlobService> blobServiceMock,
        Guid bookId,
        Guid categoryId,
        Guid publisherId,
        Guid authorId
    )
    {
        // Arrange
        repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync(It.IsAny<Guid>(), true, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Book?)null);

        var command = new UpdateBookCommand
        {
            Id = bookId,
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = categoryId,
            PublisherId = publisherId,
            AuthorIds = [authorId],
            ImageUrn = "orphaned-new-image.jpg",
        };

        var handler = new UpdateBookHandler(repositoryMock.Object, blobServiceMock.Object);

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        blobServiceMock.Verify(
            x => x.DeleteFileAsync("orphaned-new-image.jpg", CancellationToken.None),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenStockQuantityAndLowerPrice_WhenHandling_ThenShouldUpdateStockAndPublishPriceChangedEvent(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IMessageBus> messageBusMock,
        Book book
    )
    {
        // Arrange
        book.Update(
            "Clean Architecture",
            "Updated",
            50.00m,
            null,
            null,
            (CategoryId)book.CategoryId!,
            (PublisherId)book.PublisherId!,
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        BookPriceChangedIntegrationEvent? publishedEvent = null;
        messageBusMock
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

        var handler = new UpdateBookHandler(repositoryMock.Object, null, messageBusMock.Object);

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
    [CatalogAutoDataSource]
    internal async Task GivenHigherPrice_WhenHandling_ThenShouldNotPublishPriceChangedEvent(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IMessageBus> messageBusMock,
        Book book
    )
    {
        // Arrange
        book.Update(
            "Clean Architecture",
            "Updated",
            30.00m,
            null,
            null,
            (CategoryId)book.CategoryId!,
            (PublisherId)book.PublisherId!,
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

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

        var handler = new UpdateBookHandler(repositoryMock.Object, null, messageBusMock.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        messageBusMock.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<BookPriceChangedIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Never
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenOutOfStockBookRestocked_WhenHandling_ThenShouldPublishRestockedEventsAndMarkAlertsNotified(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IStockAlertRepository> alertRepositoryMock,
        [Frozen] Mock<IMessageBus> messageBusMock,
        Book book
    )
    {
        // Arrange
        book.SetStockQuantity(0);
        var alert = new StockAlert(
            book.Id,
            "user-1",
            "Alice Smith",
            "alice@example.com",
            DateTime.UtcNow.AddDays(-1)
        );

        repositoryMock
            .Setup(x => x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repositoryMock
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        alertRepositoryMock
            .Setup(x =>
                x.ListAsync(It.IsAny<ISpecification<StockAlert>>(), It.IsAny<CancellationToken>())
            )
            .ReturnsAsync([alert]);

        BookRestockedIntegrationEvent? publishedEvent = null;
        messageBusMock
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
            repositoryMock.Object,
            null,
            messageBusMock.Object,
            alertRepositoryMock.Object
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
    [CatalogAutoDataSource]
    internal async Task GivenNewImage_WhenHandlingAndCleanupFail_ThenShouldLogErrorAndRethrowOriginal(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IBlobService> blobServiceMock,
        [Frozen] Mock<ILogger<UpdateBookHandler>> loggerMock,
        Guid bookId,
        Guid categoryId,
        Guid publisherId,
        Guid authorId
    )
    {
        // Arrange
        repositoryMock
            .Setup(x =>
                x.GetByIdForUpdateAsync(It.IsAny<Guid>(), true, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync((Book?)null);

        blobServiceMock
            .Setup(x => x.DeleteFileAsync("orphaned-new-image.jpg", CancellationToken.None))
            .ThrowsAsync(new IOException("Blob cleanup error"));

        var command = new UpdateBookCommand
        {
            Id = bookId,
            Name = "Test Book",
            Description = "Description",
            Price = 10.99m,
            CategoryId = categoryId,
            PublisherId = publisherId,
            AuthorIds = [authorId],
            ImageUrn = "orphaned-new-image.jpg",
        };

        var handler = new UpdateBookHandler(
            repositoryMock.Object,
            blobServiceMock.Object,
            logger: loggerMock.Object
        );

        // Act & Assert
        await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        loggerMock.Verify(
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
    [CatalogAutoDataSource]
    internal async Task GivenOutboxAndDbContextUnitOfWork_WhenHandling_ThenShouldEnrollAndFlushViaOutbox(
        [Frozen] Mock<IBookRepository> repositoryMock,
        [Frozen] Mock<IDbContextOutbox> outboxMock,
        Book book
    )
    {
        // Arrange
        var dbContext = new CatalogDbContext(
            new DbContextOptionsBuilder<CatalogDbContext>().Options
        );

        try
        {
            repositoryMock
                .Setup(x =>
                    x.GetByIdForUpdateAsync((Guid)book.Id, true, It.IsAny<CancellationToken>())
                )
                .ReturnsAsync(book);
            repositoryMock.SetupGet(x => x.UnitOfWork).Returns(dbContext);

            outboxMock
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

            var handler = new UpdateBookHandler(repositoryMock.Object, outbox: outboxMock.Object);

            // Act
            await handler.Handle(command, CancellationToken.None);

            // Assert
            outboxMock.Verify(x => x.Enroll(dbContext), Times.Once);
            outboxMock.Verify(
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
