using System.Net.Sockets;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace BookWorm.Notification.Infrastructure.Senders;

internal static class ResilienceExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void AddMailResiliencePipeline()
        {
            var services = builder.Services;

            services
                .AddOptionsWithValidateOnStart<CircuitBreakerStrategyOptions>(
                    nameof(CircuitBreakerStrategyOptions)
                )
                .BindConfiguration(nameof(CircuitBreakerStrategyOptions))
                .ValidateDataAnnotations();

            services.PostConfigure<CircuitBreakerStrategyOptions>(
                nameof(CircuitBreakerStrategyOptions),
                options => options.ShouldHandle = CreateTransientExceptionPredicate()
            );

            services
                .AddOptionsWithValidateOnStart<RetryStrategyOptions>(nameof(RetryStrategyOptions))
                .BindConfiguration(nameof(RetryStrategyOptions))
                .ValidateDataAnnotations();

            services.PostConfigure<RetryStrategyOptions>(nameof(RetryStrategyOptions), options =>
            {
                options.ShouldHandle = CreateTransientExceptionPredicate();
                options.BackoffType = DelayBackoffType.Exponential;
                options.UseJitter = true;
            });

            services
                .AddOptionsWithValidateOnStart<TimeoutStrategyOptions>(
                    nameof(TimeoutStrategyOptions)
                )
                .Configure(options => options.Timeout = TimeSpan.FromSeconds(30))
                .BindConfiguration(nameof(TimeoutStrategyOptions))
                .ValidateDataAnnotations();

            services.PostConfigure<TimeoutStrategyOptions>(
                nameof(TimeoutStrategyOptions),
                options =>
                {
                    options.TimeoutGenerator = null;
                    options.OnTimeout = null;
                }
            );

            services.AddResiliencePipeline(nameof(Notification), (pipelineBuilder, context) =>
            {
                context.EnableReloads<CircuitBreakerStrategyOptions>(
                    nameof(CircuitBreakerStrategyOptions)
                );
                context.EnableReloads<RetryStrategyOptions>(nameof(RetryStrategyOptions));
                context.EnableReloads<TimeoutStrategyOptions>(nameof(TimeoutStrategyOptions));

                var provider = context.ServiceProvider;
                var circuitBreakerOptions = provider
                    .GetRequiredService<IOptionsMonitor<CircuitBreakerStrategyOptions>>()
                    .Get(nameof(CircuitBreakerStrategyOptions));
                var retryOptions = provider
                    .GetRequiredService<IOptionsMonitor<RetryStrategyOptions>>()
                    .Get(nameof(RetryStrategyOptions));
                var timeoutOptions = provider
                    .GetRequiredService<IOptionsMonitor<TimeoutStrategyOptions>>()
                    .Get(nameof(TimeoutStrategyOptions));

                pipelineBuilder.AddRetry(retryOptions);
                pipelineBuilder.AddCircuitBreaker(circuitBreakerOptions);
                pipelineBuilder.AddTimeout(timeoutOptions);
            });
        }
    }

    private static PredicateBuilder<object> CreateTransientExceptionPredicate()
    {
        return new PredicateBuilder()
            .Handle<CommandException>(ex => ex.IsTransient)
            .Handle<ProtocolException>()
            .Handle<SocketException>()
            .Handle<IOException>()
            .Handle<TimeoutException>()
            .Handle<TimeoutRejectedException>();
    }
}
