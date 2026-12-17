using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate.Specifications;
using BookWorm.Catalog.Features.Publishers.Delete;

namespace BookWorm.Catalog.UnitTests.Features.Publishers.Delete;

public sealed class DeletePublisherValidatorTests
{
    private readonly Mock<IBookRepository> _mockRepository = new();
    private readonly DeletePublisherValidator _validator;

    public DeletePublisherValidatorTests()
    {
        _validator = [with(_mockRepository.Object)];
    }

    [Test]
    public async Task GivenValidCommandWithNoBooks_WhenValidating_ThenShouldBeValid()
    {
        // Arrange
        var publisherId = Guid.CreateVersion7();
        var command = new DeletePublisherCommand(publisherId);

        _mockRepository
            .Setup(x => x.AnyAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.ShouldBeTrue();
        result.Errors.ShouldBeEmpty();
    }

    [Test]
    public async Task GivenValidCommandWithExistingBooks_WhenValidating_ThenShouldBeInvalid()
    {
        // Arrange
        var publisherId = Guid.CreateVersion7();
        var command = new DeletePublisherCommand(publisherId);

        _mockRepository
            .Setup(x => x.AnyAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _validator.ValidateAsync(command);

        // Assert
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldHaveSingleItem();
        result.Errors[0].ErrorMessage.ShouldBe("Publisher has books and cannot be deleted");
        result.Errors[0].PropertyName.ShouldBe("Id");
    }

    [Test]
    public async Task GivenEmptyGuid_WhenValidating_ThenShouldCallRepositoryWithEmptyGuid()
    {
        // Arrange
        var command = new DeletePublisherCommand(Guid.Empty);

        _mockRepository
            .Setup(x => x.AnyAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        await _validator.ValidateAsync(command);

        // Assert
        _mockRepository.Verify(
            x => x.AnyAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenRepositoryThrowsException_WhenValidating_ThenShouldPropagateException()
    {
        // Arrange
        var publisherId = Guid.CreateVersion7();
        var command = new DeletePublisherCommand(publisherId);
        var expectedException = new InvalidOperationException("Database error");

        _mockRepository
            .Setup(x => x.AnyAsync(It.IsAny<BookFilterSpec>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(async () =>
            await _validator.ValidateAsync(command)
        );

        exception.Message.ShouldBe("Database error");
    }

    [Test]
    public async Task GivenCancellationToken_WhenValidating_ThenShouldPassTokenToRepository()
    {
        // Arrange
        var publisherId = Guid.CreateVersion7();
        var command = new DeletePublisherCommand(publisherId);
        var cancellationToken = new CancellationToken(true);

        _mockRepository
            .Setup(x => x.AnyAsync(It.IsAny<BookFilterSpec>(), cancellationToken))
            .ReturnsAsync(false);

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(async () =>
            await _validator.ValidateAsync(command, cancellationToken)
        );
    }
}
