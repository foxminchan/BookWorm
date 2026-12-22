using System.Net;
using BookWorm.Constants.Aspire;
using BookWorm.Contracts;
using BookWorm.Testing.Aspire;

namespace BookWorm.Notification.IntegrationTests;

public sealed class NotificationIntegrationTests
{
    private static readonly TimeSpan _deliveryTimeout = TimeSpan.FromSeconds(30);
    private static readonly Faker _faker = new();

    [ClassDataSource<NotificationFixture>(Shared = SharedType.PerClass)]
    public required NotificationFixture Fixture { get; init; }

    [Test]
    public async Task AliveAndHealthEndpoints_ShouldReturnOk(CancellationToken cancellationToken)
    {
        using var client = Fixture.CreateNotificationClient();

        var aliveResponse = await client.GetAsync("/alive", cancellationToken);
        var healthResponse = await client.GetAsync("/health", cancellationToken);

        aliveResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        healthResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task PlaceOrderCommand_ShouldRenderAndDeliverEmailToMailPit(
        CancellationToken cancellationToken
    )
    {
        var email = _faker.Internet.Email();
        var command = new PlaceOrderCommand(
            basketId: Guid.CreateVersion7(),
            fullName: _faker.Name.FullName(),
            email: email,
            orderId: Guid.CreateVersion7(),
            totalMoney: 49.95m
        );

        var broker = await Fixture.GetConnectionStringAsync(Components.Broker, cancellationToken);
        var registry = await Fixture.GetConnectionStringAsync(
            Components.SchemaRegistry,
            cancellationToken
        );

        await KafkaTestClient.PublishAsync(
            broker,
            registry,
            command,
            applicationName: "BookWorm.Notification",
            cancellationToken: cancellationToken
        );

        var mailpit = new MailPitClient(Fixture.CreateMailPitClient());
        MailPitMessageSummary? delivered = null;

        await AsyncPolling.WaitUntilAsync(
            async ct =>
            {
                delivered = await mailpit.FindMessageForRecipientAndSubjectAsync(
                    email,
                    "Received Successfully",
                    ct
                );
                return delivered is not null;
            },
            _deliveryTimeout,
            failureMessage: $"Expected PlaceOrder email for '{email}' in MailPit.",
            cancellationToken: cancellationToken
        );

        delivered.ShouldNotBeNull();
    }

    [Test]
    public async Task CompleteOrderCommand_ShouldRenderAndDeliverEmailToMailPit(
        CancellationToken cancellationToken
    )
    {
        var email = _faker.Internet.Email();
        var command = new CompleteOrderCommand(
            orderId: Guid.CreateVersion7(),
            fullName: _faker.Name.FullName(),
            email: email,
            totalMoney: 29.50m
        );

        var broker = await Fixture.GetConnectionStringAsync(Components.Broker, cancellationToken);
        var registry = await Fixture.GetConnectionStringAsync(
            Components.SchemaRegistry,
            cancellationToken
        );

        await KafkaTestClient.PublishAsync(
            broker,
            registry,
            command,
            applicationName: "BookWorm.Notification",
            cancellationToken: cancellationToken
        );

        var mailpit = new MailPitClient(Fixture.CreateMailPitClient());
        MailPitMessageSummary? delivered = null;

        await AsyncPolling.WaitUntilAsync(
            async ct =>
            {
                delivered = await mailpit.FindMessageForRecipientAndSubjectAsync(
                    email,
                    "Completed and Shipped",
                    ct
                );
                return delivered is not null;
            },
            _deliveryTimeout,
            failureMessage: $"Expected CompleteOrder email for '{email}' in MailPit.",
            cancellationToken: cancellationToken
        );

        delivered.ShouldNotBeNull();
    }

    [Test]
    public async Task CancelOrderCommand_ShouldRenderAndDeliverEmailToMailPit(
        CancellationToken cancellationToken
    )
    {
        var email = _faker.Internet.Email();
        var command = new CancelOrderCommand(
            orderId: Guid.CreateVersion7(),
            fullName: _faker.Name.FullName(),
            email: email,
            totalMoney: 19.00m
        );

        var broker = await Fixture.GetConnectionStringAsync(Components.Broker, cancellationToken);
        var registry = await Fixture.GetConnectionStringAsync(
            Components.SchemaRegistry,
            cancellationToken
        );

        await KafkaTestClient.PublishAsync(
            broker,
            registry,
            command,
            applicationName: "BookWorm.Notification",
            cancellationToken: cancellationToken
        );

        var mailpit = new MailPitClient(Fixture.CreateMailPitClient());
        MailPitMessageSummary? delivered = null;

        await AsyncPolling.WaitUntilAsync(
            async ct =>
            {
                delivered = await mailpit.FindMessageForRecipientAndSubjectAsync(
                    email,
                    "Canceled",
                    ct
                );
                return delivered is not null;
            },
            _deliveryTimeout,
            failureMessage: $"Expected CancelOrder email for '{email}' in MailPit.",
            cancellationToken: cancellationToken
        );

        delivered.ShouldNotBeNull();
    }

    [Test]
    public async Task DuplicatePlaceOrderCommand_ShouldDeliverOnlyOneEmail(
        CancellationToken cancellationToken
    )
    {
        var email = _faker.Internet.Email();
        var orderId = Guid.CreateVersion7();
        var basketId = Guid.CreateVersion7();
        var fullName = _faker.Name.FullName();

        var first = new PlaceOrderCommand(basketId, fullName, email, orderId, 39.99m);
        var duplicate = new PlaceOrderCommand(basketId, fullName, email, orderId, 39.99m);

        var broker = await Fixture.GetConnectionStringAsync(Components.Broker, cancellationToken);
        var registry = await Fixture.GetConnectionStringAsync(
            Components.SchemaRegistry,
            cancellationToken
        );

        await KafkaTestClient.PublishAsync(
            broker,
            registry,
            first,
            applicationName: "BookWorm.Notification",
            cancellationToken: cancellationToken
        );

        var mailpit = new MailPitClient(Fixture.CreateMailPitClient());

        await AsyncPolling.WaitUntilAsync(
            async ct => (await mailpit.CountMessagesForRecipientAsync(email, ct)) == 1,
            _deliveryTimeout,
            failureMessage: $"Expected first PlaceOrder email for '{email}' in MailPit.",
            cancellationToken: cancellationToken
        );

        await KafkaTestClient.PublishAsync(
            broker,
            registry,
            duplicate,
            applicationName: "BookWorm.Notification",
            cancellationToken: cancellationToken
        );

        // Give the consumer time to receive and deduplicate the duplicate command.
        await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

        var count = await mailpit.CountMessagesForRecipientAsync(email, cancellationToken);
        count.ShouldBe(1);
    }
}
