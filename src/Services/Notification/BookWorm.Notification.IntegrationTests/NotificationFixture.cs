using Aspire.Hosting;
using BookWorm.Constants.Aspire;
using BookWorm.Testing.Aspire;

namespace BookWorm.Notification.IntegrationTests;

public sealed class NotificationFixture : AspireAppFixture
{
    public HttpClient CreateNotificationClient()
    {
        var client = CreateHttpClient(Services.Notification, "http");
        client.Timeout = TimeSpan.FromSeconds(15);
        return client;
    }

    public HttpClient CreateMailPitClient()
    {
        return CreateHttpClient(Components.MailPit, "http");
    }

    protected override void ConfigureApplication(IDistributedApplicationBuilder builder)
    {
        var (broker, schemaRegistry) = builder.AddEphemeralMessaging();
        var redis = builder.AddEphemeralRedis();
        var mailpit = builder.AddEphemeralMailPit();

        builder
            .AddServiceUnderTest(
                Services.Notification,
                "src/Services/Notification/BookWorm.Notification/BookWorm.Notification.csproj"
            )
            .WithReference(mailpit)
            .WaitFor(mailpit)
            .WithReference(broker)
            .WaitFor(broker)
            .WithReference(schemaRegistry)
            .WaitFor(schemaRegistry)
            .WithReference(redis)
            .WaitFor(redis)
            .WithEnvironment("HMAC__Key", DefaultTestHmacKey)
            .WithHttpHealthCheck("/health");
    }

    protected override async Task WaitForResourcesAsync(CancellationToken cancellationToken)
    {
        ForwardResourceLogs(Services.Notification);

        await WaitForResourceHealthyAsync(
            Services.Notification,
            DefaultStartupTimeout,
            cancellationToken
        );
    }
}
