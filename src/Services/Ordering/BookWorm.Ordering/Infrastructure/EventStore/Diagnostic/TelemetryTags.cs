using BookWorm.Chassis.OpenTelemetry.ActivityScope;

namespace BookWorm.Ordering.Infrastructure.EventStore.Diagnostic;

internal static class TelemetryTags
{
    public const string Stream = $"{ActivitySourceProvider.DefaultSourceName}.stream";
}
