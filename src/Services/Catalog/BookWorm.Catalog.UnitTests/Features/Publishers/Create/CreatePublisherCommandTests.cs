using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Features.Publishers.Create;

namespace BookWorm.Catalog.UnitTests.Features.Publishers.Create;

internal sealed class CreatePublisherCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCommand_WhenHandlingCreatePublisher_ThenShouldCallAddAsync(
        [Frozen] Mock<IPublisherRepository> repositoryMock,
        CreatePublisherHandler handler,
        CreatePublisherCommand command,
        PublisherId expectedId
    )
    {
        // Arrange
        var publisher = new Publisher(command.Name) { Id = expectedId };

        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Publisher>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(publisher);

        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe((Guid)expectedId);
        repositoryMock.Verify(
            r =>
                r.AddAsync(
                    It.Is<Publisher>(p => p.Name == command.Name),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenRepositoryThrowsException_WhenHandlingCreatePublisher_ThenShouldThrowException(
        [Frozen] Mock<IPublisherRepository> repositoryMock,
        CreatePublisherHandler handler,
        CreatePublisherCommand command
    )
    {
        // Arrange
        repositoryMock
            .Setup(r => r.AddAsync(It.IsAny<Publisher>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new("Database error"));

        // Act & Assert
        await Should.ThrowAsync<Exception>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );
    }
}
