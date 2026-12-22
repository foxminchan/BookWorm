namespace BookWorm.Testing.Aspire;

/// <summary>
///     Polling helper for eventually consistent assertions (Kafka delivery, MailPit inbox, Quartz history).
/// </summary>
public static class AsyncPolling
{
    public static async Task WaitUntilAsync(
        Func<CancellationToken, Task<bool>> condition,
        TimeSpan timeout,
        TimeSpan? pollInterval = null,
        string? failureMessage = null,
        CancellationToken cancellationToken = default
    )
    {
        var interval = pollInterval ?? TimeSpan.FromMilliseconds(250);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        while (true)
        {
            if (await condition(timeoutCts.Token))
            {
                return;
            }

            try
            {
                await Task.Delay(interval, timeoutCts.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException(
                    failureMessage
                        ?? $"Condition was not satisfied within {timeout.TotalSeconds:F1}s."
                );
            }
        }
    }
}
