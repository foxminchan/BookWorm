using JasperFx.Events.Daemon;

namespace BookWorm.Ordering.Infrastructure.EventStore.Configs;

internal sealed class MartenConfigs
{
    public const string DefaultSchema = "public";
    public bool UseMetadata { get; init; } = true;
    public string WriteModelSchema { get; init; } = DefaultSchema;
    public string ReadModelSchema { get; init; } = DefaultSchema;
    public DaemonMode DaemonMode { get; init; } = DaemonMode.Solo;
}
