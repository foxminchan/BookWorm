using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TUnit.Core.Interfaces;

namespace BookWorm.Testing.Aspire;

/// <summary>
///     Base fixture for per-service Aspire integration tests using ephemeral containers.
///     Subclasses define only the resources required by the service under test.
/// </summary>
public abstract class AspireAppFixture : IAsyncInitializer, IAsyncDisposable
{
    public const string DefaultTestHmacKey =
        "dGVzdC1obWFjLWtleS1mb3ItaW50ZWdyYXRpb24tdGVzdHMtMzItYnl0ZXM=";

    protected static readonly TimeSpan DefaultStartupTimeout = TimeSpan.FromMinutes(3);

    private DistributedApplication? _app;
    private CancellationTokenSource? _logForwardingCts;
    private readonly List<Task> _logForwardingTasks = [];

    protected DistributedApplication App =>
        _app
        ?? throw new InvalidOperationException(
            $"The Aspire application for '{GetType().Name}' has not been initialized."
        );

    public async Task InitializeAsync()
    {
        var builder = DistributedApplication.CreateBuilder(
            new DistributedApplicationOptions
            {
                DisableDashboard = true,
                AllowUnsecuredTransport = true,
            }
        );

        builder.Services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Warning);
            logging.AddFilter("Aspire.", LogLevel.Information);
        });

        ConfigureApplication(builder);

        _app = builder.Build();
        _logForwardingCts = new CancellationTokenSource();

        using var cts = new CancellationTokenSource(DefaultStartupTimeout);
        await _app.StartAsync(cts.Token);

        await WaitForResourcesAsync(cts.Token);
    }

    public async ValueTask DisposeAsync()
    {
        if (_logForwardingCts is not null)
        {
            await _logForwardingCts.CancelAsync();
            try
            {
                await Task.WhenAll(_logForwardingTasks);
            }
            catch (OperationCanceledException) { }
            _logForwardingCts.Dispose();
            _logForwardingCts = null;
        }

        if (_app is not null)
        {
            await _app.DisposeAsync();
            _app = null;
        }

        GC.SuppressFinalize(this);
    }

    protected void ForwardResourceLogs(string resourceName)
    {
        if (_logForwardingCts is null)
        {
            return;
        }

        var token = _logForwardingCts.Token;
        var loggerService = App.Services.GetRequiredService<ResourceLoggerService>();

        _logForwardingTasks.Add(
            Task.Run(
                async () =>
                {
                    try
                    {
                        await foreach (
                            var batch in loggerService
                                .WatchAsync(resourceName)
                                .WithCancellation(token)
                        )
                        {
                            foreach (var line in batch)
                            {
                                await Console.Error.WriteLineAsync(
                                    $"[{resourceName}] {line.Content}"
                                );
                            }
                        }
                    }
                    catch (OperationCanceledException) { }
                },
                token
            )
        );
    }

    public HttpClient CreateHttpClient(string resourceName, string? endpointName = null)
    {
        return App.CreateHttpClient(resourceName, endpointName);
    }

    public async Task<string> GetConnectionStringAsync(
        string resourceName,
        CancellationToken cancellationToken = default
    )
    {
        var connectionString = await App.GetConnectionStringAsync(resourceName, cancellationToken);
        return connectionString
            ?? throw new InvalidOperationException(
                $"Connection string for resource '{resourceName}' was null."
            );
    }

    public Uri GetEndpoint(string resourceName, string endpointName = "http")
    {
        return App.GetEndpoint(resourceName, endpointName);
    }

    public async Task WaitForResourceHealthyAsync(
        string resourceName,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(timeout ?? DefaultStartupTimeout);

        var notifications = App.Services.GetRequiredService<ResourceNotificationService>();
        await notifications.WaitForResourceHealthyAsync(resourceName, cts.Token);
    }

    protected abstract void ConfigureApplication(IDistributedApplicationBuilder builder);

    protected virtual Task WaitForResourcesAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
