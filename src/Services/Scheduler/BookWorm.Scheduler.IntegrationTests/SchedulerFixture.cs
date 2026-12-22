using Aspire.Hosting;
using BookWorm.Constants.Aspire;
using BookWorm.Testing.Aspire;

namespace BookWorm.Scheduler.IntegrationTests;

public sealed class SchedulerFixture : AspireAppFixture
{
    public HttpClient CreateSchedulerClient()
    {
        return CreateHttpClient(Services.Scheduler, "http");
    }

    protected override void ConfigureApplication(IDistributedApplicationBuilder builder)
    {
        var (broker, schemaRegistry) = builder.AddEphemeralMessaging();
        var postgres = builder.AddEphemeralPostgres();
        var schedulerDb = postgres.AddDatabase(Components.Database.Scheduler);

        // Omit QuartzDashboard because it requires Entra ID authentication.
        builder
            .AddServiceUnderTest(
                Services.Scheduler,
                "src/Services/Scheduler/BookWorm.Scheduler/BookWorm.Scheduler.csproj"
            )
            .WithReference(broker)
            .WaitFor(broker)
            .WithReference(schemaRegistry)
            .WaitFor(schemaRegistry)
            .WithReference(schedulerDb)
            .WaitFor(schedulerDb)
            .WithHttpHealthCheck("/health");
    }

    protected override async Task WaitForResourcesAsync(CancellationToken cancellationToken)
    {
        ForwardResourceLogs(Services.Scheduler);

        await WaitForResourceHealthyAsync(
            Services.Scheduler,
            DefaultStartupTimeout,
            cancellationToken
        );
    }
}
