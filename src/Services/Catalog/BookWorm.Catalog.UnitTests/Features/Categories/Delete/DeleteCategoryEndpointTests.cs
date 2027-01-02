using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Features.Categories.Delete;
using BookWorm.Chassis.Endpoints;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookWorm.Catalog.UnitTests.Features.Categories.Delete;

internal sealed class DeleteCategoryEndpointTests
{
    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCategoryId_WhenHandlingDeleteCategory_ThenShouldCallSenderAndReturnNoContent(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId validCategoryId
    )
    {
        // Arrange
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.HandleAsync(validCategoryId, senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == validCategoryId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidCategoryIdWithCancellationToken_WhenHandlingDeleteCategory_ThenShouldPassCancellationTokenToSender(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId validCategoryId
    )
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), cancellationToken))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.HandleAsync(
            validCategoryId,
            senderMock.Object,
            cancellationToken
        );

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == validCategoryId),
                    cancellationToken
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenEmptyGuidCategoryId_WhenHandlingDeleteCategory_ThenShouldSendCommandWithEmptyGuid(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint
    )
    {
        // Arrange
        var emptyGuid = CategoryId.From(Guid.Empty);
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.HandleAsync(emptyGuid, senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == emptyGuid),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenSenderThrowsException_WhenHandlingDeleteCategory_ThenShouldPropagateException(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId validCategoryId
    )
    {
        // Arrange
        var expectedException = new InvalidOperationException("Category deletion failed");
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act & Assert
        var exception = await Should.ThrowAsync<InvalidOperationException>(async () =>
            await endpoint.HandleAsync(validCategoryId, senderMock.Object)
        );

        exception.Message.ShouldBe("Category deletion failed");
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == validCategoryId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenMultipleSequentialRequests_WhenHandlingDeleteCategory_ThenShouldHandleEachRequestIndependently(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId categoryId1,
        CategoryId categoryId2,
        CategoryId categoryId3
    )
    {
        // Arrange
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result1 = await endpoint.HandleAsync(categoryId1, senderMock.Object);
        var result2 = await endpoint.HandleAsync(categoryId2, senderMock.Object);
        var result3 = await endpoint.HandleAsync(categoryId3, senderMock.Object);

        // Assert
        result1.ShouldBeOfType<NoContent>();
        result2.ShouldBeOfType<NoContent>();
        result3.ShouldBeOfType<NoContent>();

        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == categoryId1),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == categoryId2),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == categoryId3),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenMultipleConcurrentRequests_WhenHandlingDeleteCategory_ThenShouldHandleEachRequestConcurrently(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId[] categoryIds
    )
    {
        // Arrange
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var tasks = categoryIds.Select(id => endpoint.HandleAsync(id, senderMock.Object));
        var results = await Task.WhenAll(tasks);

        // Assert
        foreach (var result in results)
        {
            result.ShouldBeOfType<NoContent>();
        }

        foreach (var categoryId in categoryIds)
        {
            senderMock.Verify(
                s =>
                    s.Send(
                        It.Is<DeleteCategoryCommand>(c => c.Id == categoryId),
                        It.IsAny<CancellationToken>()
                    ),
                Times.Once
            );
        }

        senderMock.Verify(
            s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()),
            Times.Exactly(categoryIds.Length)
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenAlreadyCancelledToken_WhenHandlingDeleteCategory_ThenShouldThrowOperationCanceledException(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId validCategoryId
    )
    {
        // Arrange
        var cancelledToken = new CancellationToken(true);
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Should.ThrowAsync<OperationCanceledException>(async () =>
            await endpoint.HandleAsync(validCategoryId, senderMock.Object, cancelledToken)
        );

        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == validCategoryId),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenValidRequest_WhenHandlingDeleteCategory_ThenShouldCreateCorrectCommandObject(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId validCategoryId
    )
    {
        // Arrange
        DeleteCategoryCommand? capturedCommand = null;
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>(
                (command, _) => capturedCommand = command as DeleteCategoryCommand
            )
            .ReturnsAsync(Unit.Value);

        // Act
        await endpoint.HandleAsync(validCategoryId, senderMock.Object);

        // Assert
        capturedCommand.ShouldNotBeNull();
        capturedCommand.Id.ShouldBe((Guid)validCategoryId);
    }

    [Test]
    public void GivenDeleteCategoryEndpoint_WhenCheckingImplementedInterfaces_ThenShouldImplementCorrectInterface()
    {
        // Arrange & Act
        var endpoint = new DeleteCategoryEndpoint();

        // Assert
        endpoint.ShouldBeAssignableTo<IEndpoint<NoContent, CategoryId, ISender>>();
    }

    [Test]
    [CatalogAutoDataSource]
    internal void GivenCategoryId_WhenCreatingDeleteCategoryCommand_ThenPropertiesShouldBeCorrectlyInitialized(
        CategoryId validCategoryId
    )
    {
        // Arrange & Act
        var command = new DeleteCategoryCommand((Guid)validCategoryId);

        // Assert
        command.Id.ShouldBe((Guid)validCategoryId);
        command.ShouldBeAssignableTo<ICommand>();
    }

    [Test]
    [CatalogAutoDataSource]
    internal void GivenTwoDeleteCategoryCommandsWithSameId_WhenComparing_ThenShouldBeEqual(
        CategoryId validCategoryId
    )
    {
        // Arrange
        var command1 = new DeleteCategoryCommand((Guid)validCategoryId);
        var command2 = new DeleteCategoryCommand((Guid)validCategoryId);

        // Act & Assert
        command1.ShouldBe(command2);
        command1.GetHashCode().ShouldBe(command2.GetHashCode());
    }

    [Test]
    [CatalogAutoDataSource]
    internal void GivenTwoDeleteCategoryCommandsWithDifferentIds_WhenComparing_ThenShouldNotBeEqual(
        Guid categoryId1,
        Guid categoryId2
    )
    {
        // Arrange
        var command1 = new DeleteCategoryCommand(categoryId1);
        var command2 = new DeleteCategoryCommand(categoryId2);

        // Act & Assert
        command1.ShouldNotBe(command2);
        command1.GetHashCode().ShouldNotBe(command2.GetHashCode());
    }

    [Test]
    public void GivenTwoDeleteCategoryEndpointInstances_WhenComparing_ThenShouldBeDifferentInstances()
    {
        // Arrange
        var endpoint1 = new DeleteCategoryEndpoint();
        var endpoint2 = new DeleteCategoryEndpoint();

        // Act & Assert
        endpoint1.ShouldNotBeSameAs(endpoint2);
        endpoint1.ShouldNotBe(endpoint2);
    }

    [Test]
    public void GivenDeleteCategoryEndpoint_WhenCreatingInstance_ThenShouldNotThrowException()
    {
        // Arrange & Act & Assert
        Should.NotThrow(() => new DeleteCategoryEndpoint());
    }

    [Test]
    [CatalogAutoDataSource]
    internal async Task GivenSpecificGuidVersion_WhenHandlingDeleteCategory_ThenShouldHandleCorrectly(
        [Frozen] Mock<ISender> senderMock,
        DeleteCategoryEndpoint endpoint,
        CategoryId version7Guid
    )
    {
        // Arrange
        senderMock
            .Setup(s => s.Send(It.IsAny<DeleteCategoryCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Unit.Value);

        // Act
        var result = await endpoint.HandleAsync(version7Guid, senderMock.Object);

        // Assert
        result.ShouldBeOfType<NoContent>();
        senderMock.Verify(
            s =>
                s.Send(
                    It.Is<DeleteCategoryCommand>(c => c.Id == version7Guid),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }
}
