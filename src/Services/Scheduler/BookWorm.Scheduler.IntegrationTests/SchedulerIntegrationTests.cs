using System.Net;
using BookWorm.Constants.Aspire;
using BookWorm.Contracts;
using BookWorm.Testing.Aspire;
using Npgsql;

namespace BookWorm.Scheduler.IntegrationTests;

public sealed class SchedulerIntegrationTests
{
    private static readonly TimeSpan JobTimeout = TimeSpan.FromSeconds(45);

    [ClassDataSource<SchedulerFixture>(Shared = SharedType.PerClass)]
    public required SchedulerFixture Fixture { get; init; }

    [Test]
    public async Task AliveAndHealthEndpoints_ShouldReturnOk(CancellationToken cancellationToken)
    {
        using var client = Fixture.CreateSchedulerClient();

        var aliveResponse = await client.GetAsync("/alive", cancellationToken);
        var healthResponse = await client.GetAsync("/health", cancellationToken);

        aliveResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        healthResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task Startup_ShouldRegisterScheduledJobsInPostgres(
        CancellationToken cancellationToken
    )
    {
        var connectionString = await Fixture.GetConnectionStringAsync(
            Components.Database.Scheduler,
            cancellationToken
        );

        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await using var command = dataSource.CreateCommand(
            """
            SELECT job_name
            FROM qrtz_job_details
            WHERE job_group = 'Scheduler'
            ORDER BY job_name;
            """
        );

        var jobNames = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            jobNames.Add(reader.GetString(0));
        }

        jobNames.ShouldContain("HeartbeatJob");
        jobNames.ShouldContain("ProcessVectorBatchJob");
    }

    [Test]
    public async Task HeartbeatJob_ShouldRecordExecutionHistoryInPostgres(
        CancellationToken cancellationToken
    )
    {
        var connectionString = await Fixture.GetConnectionStringAsync(
            Components.Database.Scheduler,
            cancellationToken
        );

        await using var dataSource = NpgsqlDataSource.Create(connectionString);

        await AsyncPolling.WaitUntilAsync(
            async ct =>
            {
                await using var command = dataSource.CreateCommand(
                    """
                    SELECT COUNT(*)
                    FROM qrtz_execution_history
                    WHERE job_name = 'HeartbeatJob'
                      AND status = 'Success';
                    """
                );

                var count = (long?)await command.ExecuteScalarAsync(ct) ?? 0L;
                return count > 0;
            },
            JobTimeout,
            pollInterval: TimeSpan.FromSeconds(1),
            failureMessage: "Expected HeartbeatJob execution history row in Postgres.",
            cancellationToken: cancellationToken
        );
    }

    [Test]
    public async Task ProcessVectorBatchJob_WhenTriggered_ShouldPublishIntegrationEventToKafka(
        CancellationToken cancellationToken
    )
    {
        var connectionString = await Fixture.GetConnectionStringAsync(
            Components.Database.Scheduler,
            cancellationToken
        );
        var broker = await Fixture.GetConnectionStringAsync(Components.Broker, cancellationToken);
        var registry = await Fixture.GetConnectionStringAsync(
            Components.SchemaRegistry,
            cancellationToken
        );

        // Move the next fire time into the past so the running Quartz scheduler fires it immediately.
        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await using var triggerCommand = dataSource.CreateCommand(
            """
            UPDATE qrtz_triggers
            SET next_fire_time = $1
            WHERE trigger_group = 'Scheduler'
              AND trigger_name = 'ProcessVectorBatchTrigger';
            """
        );
        triggerCommand.Parameters.AddWithValue(
            DateTimeOffset.UtcNow.AddSeconds(-5).ToUnixTimeMilliseconds()
        );
        var updatedRows = await triggerCommand.ExecuteNonQueryAsync(cancellationToken);
        updatedRows.ShouldBe(1);

        var @event = await KafkaTestClient.WaitForMessageAsync<ProcessVectorBatchIntegrationEvent>(
            broker,
            registry,
            _ => true,
            JobTimeout,
            applicationName: "BookWorm.Scheduler",
            cancellationToken: cancellationToken
        );

        @event.Id.ShouldNotBe(Guid.Empty);
    }
}
