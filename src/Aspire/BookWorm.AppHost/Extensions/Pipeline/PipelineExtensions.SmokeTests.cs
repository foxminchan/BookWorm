using Aspire.Hosting.Pipelines;
using Aspire.Hosting.Yarp;
using BookWorm.AppHost.Extensions.Proxy;

namespace BookWorm.AppHost.Extensions.Pipeline;

internal static partial class PipelineExtensions
{
    private const string SmokeTestStepName = "smoke-test";
    private const int SmokeTestMaxAttempts = 5;
    private static readonly TimeSpan _smokeTestRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _smokeTestTimeout = TimeSpan.FromSeconds(15);
    private static readonly HttpClient _httpClient = new() { Timeout = _smokeTestTimeout };

    extension(IDistributedApplicationBuilder builder)
    {
        public IDistributedApplicationBuilder AddSmokeTests(IResourceBuilder<YarpResource> gateway)
        {
            if (builder.ExecutionContext.IsRunMode)
            {
                return builder;
            }

            builder.Pipeline.AddStep(
                SmokeTestStepName,
                context => RunSmokeTestsAsync(context, gateway),
                WellKnownPipelineSteps.Deploy
            );

            return builder;
        }
    }

    private static async Task RunSmokeTestsAsync(
        PipelineStepContext context,
        IResourceBuilder<YarpResource> gateway
    )
    {
        var task = await context.ReportingStep.CreateTaskAsync(
            "Verify deployed gateway responds with HTTP 2xx",
            context.CancellationToken
        );

        var origin = await ReferenceExpression
            .Create($"{gateway.GetBrowserEndpoint().PrimaryBrowserOrigin}")
            .GetValueAsync(context.CancellationToken);

        if (
            string.IsNullOrWhiteSpace(origin)
            || !Uri.TryCreate(origin, UriKind.Absolute, out var baseUri)
        )
        {
            const string message = "Failed to resolve deployed gateway URL for smoke tests.";
            await task.FailAsync(message, context.CancellationToken);
            throw new InvalidOperationException(message);
        }

        for (var attempt = 1; attempt <= SmokeTestMaxAttempts; attempt++)
        {
            Exception lastError;

            try
            {
                using var response = await _httpClient.GetAsync(baseUri, context.CancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    await task.SucceedAsync(
                        $"Gateway {baseUri} returned {(int)response.StatusCode} ({response.ReasonPhrase})",
                        context.CancellationToken
                    );
                    return;
                }

                lastError = new HttpRequestException(
                    $"Gateway {baseUri} returned {(int)response.StatusCode} ({response.ReasonPhrase})"
                );
            }
            catch (Exception ex)
                when (ex is HttpRequestException or TaskCanceledException
                    && !context.CancellationToken.IsCancellationRequested
                )
            {
                lastError = ex;
            }

            if (attempt < SmokeTestMaxAttempts)
            {
                await Task.Delay(_smokeTestRetryDelay, context.CancellationToken);
                continue;
            }

            var failureMessage =
                $"Smoke test failed for {baseUri} after {SmokeTestMaxAttempts} attempts: {lastError.Message}";
            await task.FailAsync(failureMessage, context.CancellationToken);
            throw new InvalidOperationException(failureMessage, lastError);
        }
    }
}
