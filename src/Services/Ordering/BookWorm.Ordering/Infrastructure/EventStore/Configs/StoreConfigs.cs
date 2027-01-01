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

        // Partition archived event streams in PostgreSQL
        options.Events.UseArchivedStreamPartitioning = true;

        // Track Marten connection activity in OpenTelemetry spans
        options.OpenTelemetry.TrackConnections = TrackLevel.Normal;

        configureOptions?.Invoke(options);

        return options;
    }
}
