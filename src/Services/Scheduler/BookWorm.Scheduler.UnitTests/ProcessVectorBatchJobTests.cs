using BookWorm.Contracts;
using BookWorm.Scheduler.Jobs;
using Microsoft.Extensions.Logging;
using Quartz;
using Wolverine;

namespace BookWorm.Scheduler.UnitTests;

internal sealed class ProcessVectorBatchJobTests
{
    [Test]
    [AutoMoqDataSource]
    internal async Task GivenValidDependencies_WhenExecutingJob_ThenShouldPublishExactlyOneEvent(
        [Frozen] Mock<IMessageBus> busMock,
        IJobExecutionContext context,
        ProcessVectorBatchJob job
    )
    {
        await job.Execute(context);

        busMock.Verify(
            x =>
                x.PublishAsync(
                    It.IsAny<ProcessVectorBatchIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                ),
            Times.Once
        );
    }

    [Test]
    [AutoMoqDataSource]
    internal async Task GivenPublishThrows_WhenExecutingJob_ThenShouldWrapInJobExecutionException(
        [Frozen] Mock<IMessageBus> busMock,
        IJobExecutionContext context,
        ProcessVectorBatchJob job
    )
    {
        busMock
            .Setup(x =>
                x.PublishAsync(
                    It.IsAny<ProcessVectorBatchIntegrationEvent>(),
                    It.IsAny<DeliveryOptions>()
                )
            )
            .ThrowsAsync(new InvalidOperationException("Bus failure"));

        var exception = await Should.ThrowAsync<JobExecutionException>(() =>
            job.Execute(context).AsTask()
        );

        exception.InnerException.ShouldBeOfType<InvalidOperationException>();
        exception.InnerException?.Message.ShouldBe("Bus failure");
    }

    [Test]
    [AutoMoqDataSource]
    internal async Task GivenCancellation_WhenExecutingJob_ThenShouldNotPublishEvent(
        [Frozen] Mock<IMessageBus> busMock,
        IJobExecutionContext context,
        ProcessVectorBatchJob job
    )
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            job.Execute(context, cancellation.Token).AsTask()
        );
        busMock.VerifyNoOtherCalls();
    }

    [Test]
    [AutoMoqDataSource]
    internal async Task GivenDebugLoggingEnabled_WhenExecutingJob_ThenShouldLogDebugMessage(
        [Frozen] Mock<ILogger<ProcessVectorBatchJob>> loggerMock,
        [Frozen] Mock<IJobExecutionContext> contextMock,
        ProcessVectorBatchJob job
    )
    {
        loggerMock.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(true);
        contextMock.Setup(x => x.FireInstanceId).Returns("fire-456");

        await job.Execute(contextMock.Object);

        loggerMock.Verify(
            x =>
                x.Log(
                    LogLevel.Debug,
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()
                ),
            Times.Once
        );
    }
}
