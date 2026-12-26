using BookWorm.Contracts;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Options;

namespace BookWorm.Finance.Triggers;

public sealed class UserCheckedOutTrigger(
    IAvroMessageDeserializer deserializer,
    IOptions<OrderStateMachineSettings> settings,
    ILogger<UserCheckedOutTrigger> logger
)
{
    [Function(nameof(UserCheckedOutTrigger))]
    public async Task RunAsync(
        [KafkaTrigger(
            "%BrokerList%",
            "%KafkaTopics:UserCheckedOut%",
            ConsumerGroup = Services.Finance
        )]
            KafkaRecord record,
        [DurableClient] DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var @event = await deserializer.DeserializeAsync<UserCheckedOutIntegrationEvent>(
            record.Value,
            record.Topic,
            cancellationToken
        );

        await HandleAsync(@event, client, cancellationToken);
    }

    internal async Task HandleAsync(
        UserCheckedOutIntegrationEvent @event,
        DurableTaskClient client,
        CancellationToken cancellationToken
    )
    {
        var instanceId = @event.OrderId.ToString();

        var existing = await client.GetInstanceAsync(instanceId, cancellationToken);
        if (existing is not null)
        {
            logger.LogWarning(
                "Duplicate checkout event ignored for order {OrderId}",
                @event.OrderId
            );
            return;
        }

        var currentSettings = settings.Value;
        var input = new OrderOrchestrationInput(
            @event.OrderId,
            @event.BasketId,
            @event.FullName,
            @event.Email,
            @event.TotalMoney,
            currentSettings.MaxAttempts,
            currentSettings.MaxRetryTimeout,
            @event.ItemsJson
        );

        await client.ScheduleNewOrchestrationInstanceAsync(
            nameof(OrderOrchestrator),
            input,
            new() { InstanceId = instanceId },
            cancellationToken
        );

        logger.LogInformation(
            "Started {OrchestratorName} for order {OrderId}",
            nameof(OrderOrchestrator),
            @event.OrderId
        );
    }
}
