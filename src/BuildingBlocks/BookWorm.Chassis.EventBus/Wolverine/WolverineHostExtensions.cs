using System.Reflection;
using System.Text.Json;
using Avro;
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
using Wolverine.Persistence;
using Wolverine.Postgresql;
using Wolverine.Runtime.Serialization;
using Wolverine.ServiceDefaults;

namespace BookWorm.Chassis.EventBus.Wolverine;

public static class WolverineHostExtensions
{
    public const string SchemaName = "wolverine";

    extension(IHostApplicationBuilder builder)
    {
        /// <summary>
        ///     Registers WolverineFx with Kafka transport (Schema Registry-backed Avro),
        ///     resilient error handling, BookWorm header propagation policies, OpenTelemetry,
        ///     and readiness health checks. When no broker connection string is configured the
        ///     call is a no-op so services can start without a live Kafka cluster (FR-015).
        /// </summary>
        /// <param name="configure">
        ///     Optional callback for additional <see cref="WolverineOptions" />
        ///     customization (e.g. durable outbox/inbox, handler discovery, or endpoint overrides).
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

            builder.AddAvroSchemaRegistry();

            services.AddWolverine(ExtensionDiscovery.ManualOnly, opts =>
            {
                // Log the start of every message execution at Debug level so OTel/structured
                // logs capture message flow without flooding production logs (T045).
                opts.Policies.LogMessageStarting(LogLevel.Debug);

                // ── Envelope rules (BookWorm header propagation) ───────────────────
                opts.Policies.PropagateIncomingHeadersToOutgoing("requestid");

                // UserIdEnvelopeMiddleware stamps the HTTP user ID into envelope headers.
                // Resolves from DI so the shared IHttpContextAccessor instance is used.
                opts.Services.AddSingleton<IEnvelopeRule, UserIdEnvelopeMiddleware>();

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

    extension(PolicyExpression policy)
    {
        /// <summary>
        ///     Applies the default BookWorm transient retry policy (50ms, 250ms, 1s cooldowns
        ///     with full jitter) and moves exhausted messages to the error queue.
        /// </summary>
        public void ApplyDefaultTransientRetry()
        {
            policy
                .RetryWithCooldown(
                    TimeSpan.FromMilliseconds(50),
                    TimeSpan.FromMilliseconds(250),
                    TimeSpan.FromSeconds(1)
                )
                .WithFullJitter()
                .Then.MoveToErrorQueue();
        }
    }

    extension(WolverineOptions opts)
    {
        /// <summary>
        ///     Enables durable outbox/inbox policies, message retention, dead letter expiration,
        ///     and startup resource setup for services backed by a durable message store.
        /// </summary>
        public void EnableDurableMessaging()
        {
            opts.Policies.UseDurableOutboxOnAllSendingEndpoints();
            opts.Policies.UseDurableInboxOnAllListeners();
            // Durable services deduplicate incoming messages on Envelope.Id for
            // KeepAfterMessageHandling (1h). Non-durable services (Basket, Notification)
            // deduplicate on @event.Id for 24h via FusionCacheIdempotencyGuard.
            opts.Policies.AutoApplyTransactions(IdempotencyStyle.Eager);
            opts.Policies.AutoApplyIdempotencyOnNonTransactionalHandlers();
            opts.Durability.KeepAfterMessageHandling = TimeSpan.FromHours(1);
            opts.Durability.DeadLetterQueueExpiration = TimeSpan.FromDays(7);

            // Ensures the Wolverine schema (wolverine_incoming, wolverine_outgoing, etc.)
            // is created on first boot without requiring a manual migration step (T040).
            opts.Services.AddResourceSetupOnStartup();
        }

        private void ConfigureDefaultErrorHandling()
        {
            opts.OnException<TimeoutException>()
                .Or<HttpRequestException>()
                .Or<DbUpdateConcurrencyException>()
                .Or<NpgsqlException>(ex => ex.IsTransient)
                .ApplyDefaultTransientRetry();

            opts.OnException<JsonException>()
                .Or<FormatException>()
                .Or<AvroException>()
                .Or<InvalidDataException>()
                .Or<InvalidEnvelopeException>()
                .MoveToErrorQueue();
        }

        /// <summary>
        ///     Configures PostgreSQL durable outbox/inbox storage when the specified connection
        ///     string is present.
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

            opts.PersistMessagesWithPostgresqlUsingNamedConnection(connectionName, SchemaName);
            opts.EnableDurableMessaging();
        }

        /// <summary>
        ///     Configures PostgreSQL durable outbox/inbox storage and EF Core lightweight
        ///     transactional middleware (compatible with <c>EnableRetryOnFailure</c>) when
        ///     the specified connection string is present.
        /// </summary>
        /// <param name="configuration">Application configuration containing connection strings.</param>
        /// <param name="connectionName">Name of the PostgreSQL connection string.</param>
        public void UseEntityFrameworkCoreOutbox(
            IConfiguration configuration,
            string connectionName
        )
        {
            var connectionString = configuration.GetConnectionString(connectionName);

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return;
            }

            opts.UsePostgresOutbox(configuration, connectionName);
            opts.UseEntityFrameworkCoreTransactions(TransactionMiddlewareMode.Lightweight);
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

            AvroPocoSchemaRegistryWolverineSerializer? sharedSerializer = null;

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

                        sharedSerializer ??= new(
                            schemaRegistry,
                            new()
                            {
                                SubjectNameStrategy = SubjectNameStrategy.TopicName,
                                AutoRegisterSchemas = environment.IsDevelopment(),
                            }
                        );

                        topic.DefaultSerializer = sharedSerializer;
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
                    opts.PublishMessage(messageType).ToKafkaTopic(topic);
                }
            }

            foreach (var messageType in assemblies.GetHandledIntegrationEventTypes())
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
