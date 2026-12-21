using JasperFx.OpenTelemetry;
using Weasel.Core;

namespace BookWorm.Ordering.Infrastructure.EventStore.Configs;

internal static class StoreConfigs
{
    public static StoreOptions SetStoreOptions(
        MartenConfigs martenConfig,
        Action<StoreOptions>? configureOptions = null
    )
    {
        var options = new StoreOptions();
        var schemaName = Environment.GetEnvironmentVariable("SchemaName");

        options.Events.DatabaseSchemaName = schemaName ?? martenConfig.WriteModelSchema;
        options.DatabaseSchemaName = schemaName ?? martenConfig.ReadModelSchema;

        options.UseSystemTextJsonForSerialization(EnumStorage.AsString);

        if (martenConfig.UseMetadata)
        {
            options.Events.MetadataConfig.CausationIdEnabled = true;
            options.Events.MetadataConfig.CorrelationIdEnabled = true;
            options.Events.MetadataConfig.HeadersEnabled = true;
        }

        // Let's leverage PostgreSQL table partitioning
        options.Events.UseArchivedStreamPartitioning = true;

        // Turn on Otel tracing for connection activity and
        // also tag events to each span for all the Marten "write"
        // operations
        options.OpenTelemetry.TrackConnections = TrackLevel.Normal;

        configureOptions?.Invoke(options);

        return options;
    }
}
