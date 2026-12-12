using BookWorm.Catalog.Ingestion;
using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Contracts;
using Microsoft.Extensions.Logging;

namespace BookWorm.Catalog.ContractTests.Consumers;

[Category("PactConsumer")]
public sealed class ProcessVectorBatchConsumerTests
{
    private static readonly Guid _messageId = Guid.Parse("0194e8a0-0000-7000-8000-000000000044");
    private static readonly DateTime _creationDate = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Test]
    public async Task GivenProcessVectorBatchEvent_WhenPublished_ThenConsumerShouldConsumeItAndProcessVectorBatch()
    {
        // Arrange
        var processorMock = new Mock<IVectorBatchProcessor>();
        processorMock.Setup(x => x.ProcessAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var @event = new ProcessVectorBatchIntegrationEvent
        {
            Id = _messageId,
            CreationDate = _creationDate,
        };

        // Act
        await PactTests.Helper.VerifyConsumerMessageAsync(
            "Catalog",
            "Scheduler",
            @event,
            async pactEvent =>
            {
                var deserializerMock = new Mock<IAvroMessageDeserializer>();
                deserializerMock
                    .Setup(x =>
                        x.DeserializeAsync<ProcessVectorBatchIntegrationEvent>(
                            It.IsAny<ReadOnlyMemory<byte>>(),
                            "scheduler.process-vector-batch",
                            It.IsAny<CancellationToken>()
                        )
                    )
                    .ReturnsAsync(pactEvent);

                var function = new ProcessVectorBatchFunction(
                    processorMock.Object,
                    deserializerMock.Object,
                    Mock.Of<ILogger<ProcessVectorBatchFunction>>()
                );

                await function.ProcessVectorBatch(
                    new() { Topic = "scheduler.process-vector-batch", Value = [0x00] },
                    CancellationToken.None
                );
            }
        );

        // Assert
        processorMock.Verify(x => x.ProcessAsync(It.IsAny<CancellationToken>()), Times.Once);
        processorMock.VerifyNoOtherCalls();
    }
}
