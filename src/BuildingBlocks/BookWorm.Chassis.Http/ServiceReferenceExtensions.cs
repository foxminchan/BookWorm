using Grpc.Core;
using Grpc.Health.V1;
using Grpc.Net.ClientFactory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace BookWorm.Chassis.Http;

public static class ServiceReferenceExtensions
{
    private static readonly string _healthCheckName = nameof(Health).ToLowerInvariant();

    private static SocketsHttpHandler CreateSocketsHttpHandler()
    {
        return new()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            PooledConnectionIdleTimeout = Timeout.InfiniteTimeSpan,
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(30),
            EnableMultipleHttp2Connections = true,
        };
    }

    private static void AddGrpcHealthChecks(
        IServiceCollection services,
        Uri uri,
        string healthCheckName,
        HealthStatus failureStatus = default
    )
    {
        services
            .AddGrpcClient<Health.HealthClient>(healthCheckName, o => o.Address = uri)
            .ConfigurePrimaryHttpMessageHandler(CreateSocketsHttpHandler)
            .RemoveAllResilienceHandlers()
            .AddStandardResilienceHandler(options =>
            {
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5);
                options.Retry.MaxRetryAttempts = 1;
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
            })
            .UseBudgetedRetries();

        services
            .AddHealthChecks()
            .Add(
                new(
                    healthCheckName,
                    sp => new GrpcServiceHealthCheck(
                        sp.GetRequiredService<GrpcClientFactory>()
                            .CreateClient<Health.HealthClient>(healthCheckName)
                    ),
                    failureStatus,
                    null
                )
            );
    }

    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Adds a typed gRPC client reference with resilience and health check registration.
        /// </summary>
        /// <typeparam name="TClient">
        ///     The typed gRPC client contract.
        /// </typeparam>
        /// <param name="address">
        ///     The absolute URI of the downstream gRPC service.
        /// </param>
        /// <param name="failureStatus">
        ///     One of the enumeration values that specifies the health status reported when the health probe fails.
        /// </param>
        /// <param name="clientName">
        ///     Optional name for a separately configured gRPC client.
        /// </param>
        /// <param name="registerHealthCheck">
        ///     Whether to register a gRPC health check for the downstream service. Defaults to <see langword="true" />.
        /// </param>
        /// <returns>
        ///     An HTTP client builder for the registered gRPC client.
        /// </returns>
        /// <exception cref="ArgumentException">
        ///     Address is not a valid absolute URI.
        /// </exception>
        public IHttpClientBuilder AddGrpcServiceReference<TClient>(
            string address,
            HealthStatus failureStatus,
            string? clientName = null,
            bool registerHealthCheck = true
        )
            where TClient : class
        {
            if (!Uri.IsWellFormedUriString(address, UriKind.Absolute))
            {
                throw new ArgumentException(
                    "Address must be a valid absolute URI.",
                    nameof(address)
                );
            }

            var uri = new Uri(address);
            var builder = clientName is null
                ? services.AddGrpcClient<TClient>(o => o.Address = uri)
                : services.AddGrpcClient<TClient>(clientName, o => o.Address = uri);

            builder
                .EnableCallContextPropagation(o => o.SuppressContextNotFoundErrors = true)
                .ConfigurePrimaryHttpMessageHandler(CreateSocketsHttpHandler);

            builder
                .RemoveAllResilienceHandlers()
                .AddStandardResilienceHandler(options =>
                {
                    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
                })
                .UseBudgetedRetries();

            if (registerHealthCheck)
            {
                AddGrpcHealthChecks(
                    services,
                    uri,
                    $"{clientName ?? typeof(TClient).Name}-{_healthCheckName}",
                    failureStatus
                );
            }

            return builder;
        }
    }

    private sealed class GrpcServiceHealthCheck(Health.HealthClient healthClient) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default
        )
        {
            try
            {
                var response = await healthClient.CheckAsync(
                    new(),
                    deadline: DateTime.UtcNow.AddSeconds(5),
                    cancellationToken: cancellationToken
                );

                return response.Status switch
                {
                    HealthCheckResponse.Types.ServingStatus.Serving => HealthCheckResult.Healthy(),
                    _ => new(
                        context.Registration.FailureStatus,
                        $"gRPC health check returned status {response.Status}."
                    ),
                };
            }
            catch (RpcException exception)
            {
                return new(context.Registration.FailureStatus, exception.Status.Detail, exception);
            }
            catch (HttpRequestException exception)
            {
                return new(context.Registration.FailureStatus, exception.Message, exception);
            }
            catch (TimeoutRejectedException exception)
            {
                return new(context.Registration.FailureStatus, exception.Message, exception);
            }
            catch (BrokenCircuitException exception)
            {
                return new(context.Registration.FailureStatus, exception.Message, exception);
            }
        }
    }
}
