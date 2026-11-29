using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Features.Books.Update;
using BookWorm.Catalog.UnitTests.Fakers;
using BookWorm.Chassis.Exceptions;
using Microsoft.EntityFrameworkCore;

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
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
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
        book.Price?.OriginalPrice.ShouldBe(19.99m);
        book.Price?.DiscountPrice.ShouldBe(9.99m);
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
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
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
            book.Price?.OriginalPrice ?? 0,
            book.Price?.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
            PriceSale = book.Price?.DiscountPrice,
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
        command.ImageUrn.ShouldBe("existing-image.jpg");
    }

    [Test]
    public async Task GivenIsRemoveImageTrueAndArbitraryImageUrn_WhenHandling_ThenShouldOverwriteImageUrnWithExistingDatabaseImage()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description,
            book.Price?.OriginalPrice ?? 0,
            book.Price?.DiscountPrice,
            "db-owned-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
            PriceSale = book.Price?.DiscountPrice,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            IsRemoveImage = true,
            ImageUrn = "attacker-target-blob.jpg",
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBeNull();
        command.ImageUrn.ShouldBe("db-owned-image.jpg");
    }

    [Test]
    public async Task GivenIsRemoveImageTrueWhenBookHasNoImage_WhenHandling_ThenShouldClearImageUrn()
    {
        // Arrange
        var book = new BookFaker().Generate(1)[0];
        book.Update(
            book.Name!,
            book.Description,
            book.Price?.OriginalPrice ?? 0,
            book.Price?.DiscountPrice,
            null,
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);
        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
            PriceSale = book.Price?.DiscountPrice,
            CategoryId = (Guid)(CategoryId)book.CategoryId!,
            PublisherId = (Guid)(PublisherId)book.PublisherId!,
            AuthorIds = [.. book.BookAuthors.Select(x => (Guid)x.AuthorId)],
            IsRemoveImage = true,
            ImageUrn = "attacker-target-blob.jpg",
        };

        var handler = new UpdateBookHandler(repository.Object);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        book.Image.ShouldBeNull();
        command.ImageUrn.ShouldBeNull();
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
            book.Price?.OriginalPrice ?? 0,
            book.Price?.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name!,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
            PriceSale = book.Price?.DiscountPrice,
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
            book.Price?.OriginalPrice ?? 0,
            book.Price?.DiscountPrice,
            "existing-image.jpg",
            CategoryId.From((Guid)(CategoryId)book.CategoryId!),
            PublisherId.From((Guid)(PublisherId)book.PublisherId!),
            [.. book.BookAuthors.Select(x => x.AuthorId)]
        );

        var repository = new Mock<IBookRepository>();
        repository
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        repository
            .Setup(x => x.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name ?? string.Empty,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
            PriceSale = book.Price?.DiscountPrice,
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
            .Setup(x => x.GetByIdAsync((Guid)book.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(book);

        var command = new UpdateBookCommand
        {
            Id = (Guid)book.Id,
            Name = book.Name ?? string.Empty,
            Description = book.Description!,
            Price = book.Price?.OriginalPrice ?? 0,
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
}
