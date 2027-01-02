using System.Diagnostics;

namespace BookWorm.Chassis.OpenTelemetry.ActivityScope;

public sealed record StartActivityOptions
{
    public ActivityKind Kind { get; init; } = ActivityKind.Internal;
    public Dictionary<string, object?> Tags { get; init; } = [];

    public string? ParentId { get; init; }

    public ActivityContext? Parent { get; init; }
}
