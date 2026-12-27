namespace BookWorm.Scheduler.Jobs;

[DisallowConcurrentExecution]
internal sealed class ProcessVectorBatchJob(IMessageBus bus, ILogger<ProcessVectorBatchJob> logger)
    : IJob
{
    public async ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (logger.IsEnabled(LogLevel.Debug))
            {
                logger.LogDebug(
                    "Publishing {EventName} (FireInstanceId: {FireInstanceId})",
                    nameof(ProcessVectorBatchIntegrationEvent),
                    context.FireInstanceId
                );
            }

            await bus.PublishAsync(new ProcessVectorBatchIntegrationEvent());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new JobExecutionException(
                $"Failed to publish {nameof(ProcessVectorBatchIntegrationEvent)}.",
                ex
            );
        }
    }
}
