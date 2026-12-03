using BookWorm.Contracts;
using BookWorm.Scheduler.Jobs;
using BookWorm.Testing.Pact;
using Microsoft.Extensions.Logging;
using Quartz;
using Wolverine;

namespace BookWorm.Scheduler.ContractTests.Publishers;

[Category("PactProvider")]
public sealed class ProcessVectorBatchEventPublisherTests
{
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000060");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public async Task GivenProcessVectorBatchJob_WhenExecuted_ThenShouldMatchContract()
    {
        // Arrange
        ProcessVectorBatchIntegrationEvent? publishedEvent = null;
        var busMock = new Mock<IMessageBus>();
        busMock
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<ProcessVectorBatchIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .Callback<ProcessVectorBatchIntegrationEvent, DeliveryOptions?>(
                (message, _) => publishedEvent = message
            )
            .Returns(ValueTask.CompletedTask);

        var job = new ProcessVectorBatchJob(
            busMock.Object,
            Mock.Of<ILogger<ProcessVectorBatchJob>>()
        );
        var context = Mock.Of<IJobExecutionContext>(c =>
            c.CancellationToken == CancellationToken.None
        );

        // Act
        await job.Execute(context);

        // Assert
        var capturedEvent = (
            publishedEvent
            ?? throw new InvalidOperationException("Expected ProcessVectorBatchIntegrationEvent.")
        ) with
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        PactTests.Helper.VerifyProviderMessages(
            "Scheduler",
            new Dictionary<string, Func<object>>
            {
                [PactTestHelper.GetMessageDescription<ProcessVectorBatchIntegrationEvent>()] = () =>
                    capturedEvent,
            }
        );
    }
}
