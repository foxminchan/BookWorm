using System.Reflection;
using System.Text.Json;
using BookWorm.Chassis.EventBus.Kafka;
using BookWorm.Chassis.EventBus.Reflection;
using BookWorm.Constants.Aspire;
using BookWorm.Contracts;
using Dekaf.SchemaRegistry;
using JasperFx.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.Configuration;
using Wolverine.EntityFrameworkCore;
using Wolverine.ErrorHandling;
using Wolverine.HealthChecks;
using Wolverine.Kafka;
using Wolverine.Postgresql;
using Wolverine.ServiceDefaults;

namespace BookWorm.Chassis.EventBus.Wolverine;

public static class WolverineHostExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Registers WolverineFx with per-service Postgres durable outbox/inbox,
        ///     Schema Registry-backed Avro Kafka transport, and BookWorm header propagation
        ///     policies. When no broker connection string is configured the call is a
        ///     no-op so services can start without a live Kafka cluster (FR-015).
        /// </summary>
        /// <param name="configure">
        ///     Optional callback for additional <see cref="WolverineOptions" />
        ///     customization (e.g. service-specific handler discovery or endpoint overrides).
        /// </param>
        public void UseEventFramework(Action<WolverineOptions>? configure = null)
        {
            var services = builder.Services;
            var kafkaConnectionString = builder.Configuration.GetConnectionString(
                Components.Broker
            );

            if (string.IsNullOrWhiteSpace(kafkaConnectionString))
            {
                return;
            }

            if (
                !string.IsNullOrWhiteSpace(
                    builder.Configuration.GetConnectionString(Components.SchemaRegistry)
                )
            )
            {
                builder.AddDekafSchemaRegistryClient(Components.SchemaRegistry);
                services.AddSingleton<
                    IAvroMessageDeserializer,
                    AvroSchemaRegistryMessageDeserializer
                >();
            }

            services.AddSingleton<UserIdEnvelopeMiddleware>();

            services.AddWolverine(ExtensionDiscovery.ManualOnly, opts =>
            {
                // ── Durable outbox/inbox ──────────────────────────────────────────
                opts.Policies.UseDurableOutboxOnAllSendingEndpoints();
                opts.Policies.UseDurableInboxOnAllListeners();
                opts.Durability.KeepAfterMessageHandling = TimeSpan.FromHours(1);
                opts.Durability.DeadLetterQueueExpiration = TimeSpan.FromDays(7);

                // Ensures the Wolverine schema (wolverine_incoming, wolverine_outgoing, etc.)
                // is created on first boot without requiring a manual migration step (T040).
                opts.Services.AddResourceSetupOnStartup();

                // Log the start of every message execution at Debug level so OTel/structured
                // logs capture message flow without flooding production logs (T045).
                opts.Policies.LogMessageStarting(LogLevel.Debug);

                // ── Envelope rules (BookWorm header propagation) ───────────────────
                opts.Policies.PropagateIncomingHeadersToOutgoing("requestid");

                // UserIdEnvelopeMiddleware stamps the HTTP user ID into envelope headers.
                // Resolves from DI so the shared IHttpContextAccessor instance is used.
                opts.Services.AddSingleton<IEnvelopeRule, UserIdEnvelopeMiddleware>(sp =>
                    sp.GetRequiredService<UserIdEnvelopeMiddleware>()
                );

                // ── Resilient error handling ──────────────────────────────────────
                opts.ConfigureDefaultErrorHandling();

                // ── Kafka transport with Confluent Schema Registry (Avro) ─────────
                opts.UseKafkaWithSchemaRegistry(builder.Environment);

                // ── Service-specific customisation ─────────────────────────────────
                configure?.Invoke(opts);
            });

            services
                .AddOpenTelemetry()
                .WithTracing(tracing =>
                    tracing.AddSource([.. CritterStackTelemetry.ActivitySources])
                )
                .WithMetrics(metrics => metrics.AddMeter([.. CritterStackTelemetry.Meters]));

            services
                .AddHealthChecks()
                .AddWolverine(tags: [CritterStackServiceDefaultsExtensions.ReadyTag])
                .AddWolverineListeners(tags: [CritterStackServiceDefaultsExtensions.ReadyTag])
                .AddWolverineTransports(tags: [CritterStackServiceDefaultsExtensions.ReadyTag]);
        }
    }

    extension(WolverineOptions opts)
    {
        private void ConfigureDefaultErrorHandling()
        {
            opts.OnException<TimeoutException>()
                .Or<HttpRequestException>()
                .Or<DbUpdateConcurrencyException>()
                .Or<NpgsqlException>(ex => ex.IsTransient)
                .RetryWithCooldown(
                    TimeSpan.FromMilliseconds(50),
                    TimeSpan.FromMilliseconds(250),
                    TimeSpan.FromSeconds(1)
                )
                .WithFullJitter()
                .Then.MoveToErrorQueue();

            opts.OnException<JsonException>().Or<FormatException>().MoveToErrorQueue();
        }

        /// <summary>
        ///     Configures PostgreSQL durable outbox/inbox storage and EF Core transactional
        ///     middleware when the specified connection string is present.
        /// </summary>
        /// <param name="configuration">Application configuration containing connection strings.</param>
        /// <param name="connectionName">Name of the PostgreSQL connection string.</param>
        public void UsePostgresOutbox(IConfiguration configuration, string connectionName)
        {
            var connectionString = configuration.GetConnectionString(connectionName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return;
            }

            opts.PersistMessagesWithPostgresqlUsingNamedConnection(connectionName, "wolverine");
            opts.UseEntityFrameworkCoreTransactions();
        }

        private void UseKafkaWithSchemaRegistry(IHostEnvironment environment)
        {
            var applicationName = environment.ApplicationName;
            var environmentName = environment.EnvironmentName;
            var serviceName = applicationName.ToKebabCase();
            opts.ServiceName = serviceName;

            // ── Native Kafka dead letter queue ────────────────────────────────
            opts.UseKafkaUsingNamedConnection(Components.Broker)
                .AutoProvision()
                .DeadLetterQueueTopicName(
                    KafkaTopicRouter.CreateDeadLetterTopicName(applicationName, environmentName)
                );

            opts.Policies.PropagateGroupIdToPartitionKey();

            opts.Policies.Add(
                new LambdaEndpointPolicy<KafkaTopic>(
                    (topic, runtime) =>
                    {
                        if (
                            runtime.Services.GetService<ISchemaRegistryClient>()
                            is not { } schemaRegistry
                        )
                        {
                            return;
                        }

                        topic.DefaultSerializer = new AvroPocoSchemaRegistryWolverineSerializer(
                            schemaRegistry,
                            new()
                            {
                                SubjectNameStrategy = SubjectNameStrategy.TopicName,
                                AutoRegisterSchemas = environment.IsDevelopment(),
                            }
                        );
                    }
                )
            );
        }

        /// <summary>
        ///     Scans <see cref="BookWorm.Contracts" /> for integration messages and the specified
        ///     assemblies for handlers, configures publishing routes for owned messages, and
        ///     registers listeners for handled messages.
        /// </summary>
        /// <param name="environment">Host environment used to construct Kafka topic names.</param>
        /// <param name="assemblies">Assemblies containing integration message handlers.</param>
        public void ConfigureIntegrationEventTopicsIn(
            IHostEnvironment environment,
            params Assembly[] assemblies
        )
        {
            var currentServiceName = KafkaTopicRouter.GetServiceName(environment.ApplicationName);
            var contractTypes = typeof(IContractsMarker)
                .Assembly.GetTypes()
                .Where(type =>
                    type is { IsClass: true, IsAbstract: false }
                    && type.IsAssignableTo(typeof(IIntegrationEvent))
                );

            foreach (var messageType in contractTypes)
            {
                var identity = messageType.GetCustomAttribute<MessageIdentityAttribute>();
                var messageIdentity = identity?.Alias ?? messageType.FullName ?? messageType.Name;
                var owner = messageType.GetCustomAttribute<IntegrationMessageOwnerAttribute>();
                var topic = KafkaTopicRouter.CreateTopicName(
                    messageType,
                    environment.ApplicationName,
                    environment.EnvironmentName
                );

                opts.RegisterMessageType(messageType, messageIdentity);

                if (
                    owner is not null
                    && string.Equals(
                        owner.ServiceName.ToKebabCase(),
                        currentServiceName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    opts.PublishMessage(messageType).ToKafkaTopic(topic).TelemetryEnabled(true);
                }
            }

            var scannedTypes = assemblies.ScanIntegrationTypes();

            foreach (var messageType in scannedTypes.GetHandledIntegrationEventTypes().Distinct())
            {
                var topic = KafkaTopicRouter.CreateTopicName(
                    messageType,
                    environment.ApplicationName,
                    environment.EnvironmentName
                );
                // Route any message that exhausts its retry policy to the transport-level
                // native dead letter queue topic configured in `UseKafkaWithSchemaRegistry`.
                opts.ListenToKafkaTopic(topic).EnableNativeDeadLetterQueue();
            }
        }
    }
}
