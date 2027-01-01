using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.EventBus.Idempotency;

public static class IntegrationEventIdempotencyExtensions
{
    extension(IIntegrationEventIdempotencyGuard? idempotencyGuard)
    {
        /// <summary>
        ///     Executes <paramref name="action" /> only if the idempotency guard is acquired (or absent),
        ///     and releases the lock if <paramref name="action" /> throws an exception so broker retries can proceed.
        /// </summary>
        /// <param name="eventId">The unique identifier of the integration event being processed.</param>
        /// <param name="consumerName">The logical name of the consumer handling the event.</param>
        /// <param name="action">The asynchronous handler action to execute when the guard is acquired.</param>
        /// <param name="ttl">Optional time-to-live for the idempotency lock entry.</param>
        /// <param name="logger">Optional logger used when releasing the lock fails after a handler error.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        public Task ExecuteAsync(
            Guid eventId,
            string consumerName,
            Func<CancellationToken, Task> action,
            TimeSpan? ttl = null,
            ILogger? logger = null,
            CancellationToken cancellationToken = default
        )
        {
            return idempotencyGuard.ExecuteAsync<object?>(
                eventId,
                consumerName,
                async ct =>
                {
                    await action(ct);
                    return null;
                },
                ttl,
                logger,
                cancellationToken
            );
        }

        /// <summary>
        ///     Executes <paramref name="action" /> only if the idempotency guard is acquired (or absent),
        ///     returning <c>default</c> when already processed, and releases the lock if <paramref name="action" /> throws.
        /// </summary>
        /// <typeparam name="TResult">The result type produced by <paramref name="action" />.</typeparam>
        /// <param name="eventId">The unique identifier of the integration event being processed.</param>
        /// <param name="consumerName">The logical name of the consumer handling the event.</param>
        /// <param name="action">The asynchronous handler action to execute when the guard is acquired.</param>
        /// <param name="ttl">Optional time-to-live for the idempotency lock entry.</param>
        /// <param name="logger">Optional logger used when releasing the lock fails after a handler error.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        ///     The result returned by <paramref name="action" />, or <see langword="default" /> if the event was already
        ///     processed.
        /// </returns>
        public async Task<TResult?> ExecuteAsync<TResult>(
            Guid eventId,
            string consumerName,
            Func<CancellationToken, Task<TResult?>> action,
            TimeSpan? ttl = null,
            ILogger? logger = null,
            CancellationToken cancellationToken = default
        )
        {
            if (
                idempotencyGuard is not null
                && !await idempotencyGuard.TryAcquireAsync(
                    eventId,
                    consumerName,
                    ttl,
                    cancellationToken
                )
            )
            {
                if (logger?.IsEnabled(LogLevel.Debug) == true)
                {
                    logger.LogDebug(
                        "Skipping duplicate event {EventId} in consumer {ConsumerName}",
                        eventId,
                        consumerName
                    );
                }

                return default;
            }

            try
            {
                return await action(cancellationToken);
            }
            catch (Exception ex)
            {
                if (idempotencyGuard is null)
                {
                    throw;
                }

                try
                {
                    await idempotencyGuard.ReleaseAsync(
                        eventId,
                        consumerName,
                        CancellationToken.None
                    );
                }
                catch (Exception releaseEx)
                {
                    if (logger is null)
                    {
                        throw new AggregateException(
                            $"Failed to release idempotency lock for event {eventId} "
                                + $"in consumer '{consumerName}' after handler failure.",
                            ex,
                            releaseEx
                        );
                    }

                    logger.LogError(
                        releaseEx,
                        "Failed to release idempotency lock for event {EventId} in consumer {ConsumerName}; retries may be blocked until TTL expires",
                        eventId,
                        consumerName
                    );
                }

                throw;
            }
        }
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the opt-in <see cref="IIntegrationEventIdempotencyGuard" /> backed by FusionCache.
        /// </summary>
        /// <returns>The service collection for chaining.</returns>
        public IServiceCollection AddIntegrationEventIdempotency()
        {
            services.TryAddSingleton<
                IIntegrationEventIdempotencyGuard,
                FusionCacheIdempotencyGuard
            >();
            return services;
        }
    }
}
