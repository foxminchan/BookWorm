namespace BookWorm.Scheduler.Jobs;

[DisallowConcurrentExecution]
[ExcludeFromCodeCoverage]
internal sealed class HeartbeatJob(ILogger<HeartbeatJob> logger) : IJob
{
    public ValueTask Execute(
        IJobExecutionContext context,
        CancellationToken cancellationToken = default
    )
    {
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.LogDebug(
                "Heartbeat fired at {FireTime}, next at {NextFireTime}",
                context.FireTimeUtc,
                context.NextFireTimeUtc
            );
        }

        return ValueTask.CompletedTask;
    }
}
