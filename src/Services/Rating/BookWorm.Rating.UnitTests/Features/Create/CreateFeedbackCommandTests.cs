using System.Reflection;
using System.Security.Claims;
using BookWorm.Rating.Domain.FeedbackAggregator;
using BookWorm.Rating.Features.Create;
using BookWorm.SharedKernel.SeedWork;

namespace BookWorm.Rating.UnitTests.Features.Create;

public sealed class CreateFeedbackCommandTests
{
    private readonly CreateFeedbackCommandFaker _faker;
    private readonly CreateFeedbackHandler _handler;
    private readonly Mock<IFeedbackRepository> _repositoryMock;

    public CreateFeedbackCommandTests()
    {
        _repositoryMock = new();
        var claimsPrincipal = new ClaimsPrincipal(
            new ClaimsIdentity([new(ClaimTypes.NameIdentifier, Guid.CreateVersion7().ToString())])
        );
        _handler = new(_repositoryMock.Object, claimsPrincipal);
        _faker = new();

        _repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
    }

    private static Feedback CreateFeedbackFromCommand(CreateFeedbackCommand command)
    {
        return new(
            command.BookId,
            command.FirstName,
            command.LastName,
            command.Comment,
            command.Rating
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldAddToRepositoryAndSaveChanges()
    {
        // Arrange
        var command = _faker.Generate();

        var feedbackWithId = CreateFeedbackFromCommand(command);

        // Set a known ID for verification
        var expectedId = Guid.CreateVersion7();

        // Use reflection to set the ID since it's likely not directly settable
        typeof(Entity<FeedbackId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(feedbackWithId, FeedbackId.From(expectedId));

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedbackWithId);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(FeedbackId.From(expectedId));
        _repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<Feedback>(f =>
                        f.BookId == command.BookId
                        && f.FirstName == command.FirstName
                        && f.LastName == command.LastName
                        && f.Comment == command.Comment
                        && f.Rating == command.Rating
                    ),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldReturnCorrectId()
    {
        // Arrange
        var command = _faker.Generate();
        var expectedId = Guid.CreateVersion7();
        var feedback = CreateFeedbackFromCommand(command);

        // Use reflection to set the ID since it's likely not directly settable
        typeof(Entity<FeedbackId>)
            .GetProperty(
                nameof(Entity<>.Id),
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly
            )!
            .SetValue(feedback, FeedbackId.From(expectedId));

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(feedback);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(FeedbackId.From(expectedId));

        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenValidCommand_WhenHandlingCreateFeedback_ThenShouldCreateCorrectFeedbackEntity()
    {
        // Arrange
        var command = _faker.Generate();
        Feedback? capturedFeedback = null;

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()))
            .Callback<Feedback, CancellationToken>((f, _) => capturedFeedback = f)
            .ReturnsAsync(CreateFeedbackFromCommand(command));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedFeedback.ShouldNotBeNull();
        capturedFeedback.BookId.ShouldBe(command.BookId);
        capturedFeedback.FirstName.ShouldBe(command.FirstName);
        capturedFeedback.LastName.ShouldBe(command.LastName);
        capturedFeedback.Comment.ShouldBe(command.Comment);
        capturedFeedback.Rating.ShouldBe(command.Rating);

        _repositoryMock.Verify(
            x => x.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
        _repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    public async Task GivenAuthenticatedUser_WhenHandlingCreateFeedback_ThenShouldSetUserIdAndDeterministicFeedbackId()
    {
        // Arrange
        var command = _faker.Generate();
        var userId = Guid.CreateVersion7().ToString();
        var claimsPrincipal = new ClaimsPrincipal(
            new ClaimsIdentity([new(ClaimTypes.NameIdentifier, userId)])
        );
        var handler = new CreateFeedbackHandler(_repositoryMock.Object, claimsPrincipal);
        List<Feedback> captured = [];

        _repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()))
            .Callback<Feedback, CancellationToken>((f, _) => captured.Add(f))
            .ReturnsAsync((Feedback f, CancellationToken _) => f);

        // Act
        var firstId = await handler.Handle(command, CancellationToken.None);
        var secondId = await handler.Handle(command, CancellationToken.None);

        // Assert
        firstId.ShouldBe(secondId);
        captured.Count.ShouldBe(2);
        captured[0].UserId.ShouldBe(userId);
        captured[1].UserId.ShouldBe(userId);
    }

    [Test]
    public async Task GivenUnauthenticatedUser_WhenHandlingCreateFeedback_ThenShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var command = _faker.Generate();
        var handler = new CreateFeedbackHandler(_repositoryMock.Object);

        // Act
        var act = async () => await handler.Handle(command, CancellationToken.None);

        // Assert
        var exception = await act.ShouldThrowAsync<UnauthorizedAccessException>();
        exception.Message.ShouldBe("User is not authenticated.");
        _repositoryMock.Verify(
            r => r.AddAsync(It.IsAny<Feedback>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }
}
