using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.Catalog.Features.Publishers.Update;
using BookWorm.Chassis.Exceptions;
using Mediator;

namespace BookWorm.Catalog.UnitTests.Features.Publishers.Update;

internal sealed class UpdatePublisherCommandTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenExistingPublisher_WhenHandlingUpdatePublisherCommand_ThenShouldUpdateNameAndSaveChanges(
        [Frozen] Mock<IPublisherRepository> repositoryMock,
        UpdatePublisherHandler handler,
        Publisher publisher
    )
    {
        // Arrange
        var publisherId = publisher.Id;
        const string newName = "Updated Publisher Name";

        var command = new UpdatePublisherCommand(publisherId, newName);

        repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)publisherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(publisher);

        repositoryMock
            .Setup(r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.ShouldBe(Unit.Value);
        publisher.Name.ShouldBe(newName);
        repositoryMock.Verify(
            r => r.GetByIdAsync((Guid)publisherId, It.IsAny<CancellationToken>()),
            Times.Once
        );
        repositoryMock.Verify(
            r => r.UnitOfWork.SaveEntitiesAsync(It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenNonExistingPublisher_WhenHandlingUpdatePublisherCommand_ThenShouldThrowNotFoundException(
        [Frozen] Mock<IPublisherRepository> repositoryMock,
        UpdatePublisherHandler handler,
        PublisherId publisherId
    )
    {
        // Arrange
        var command = new UpdatePublisherCommand(publisherId, "Any Name");

        repositoryMock
            .Setup(r => r.GetByIdAsync((Guid)publisherId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Publisher)null!);

        // Act & Assert
        var exception = await Should.ThrowAsync<NotFoundException>(async () =>
            await handler.Handle(command, CancellationToken.None)
        );

        exception.Message.ShouldContain(publisherId.ToString());
    }
}
