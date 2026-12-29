using System.ComponentModel.DataAnnotations;

namespace BookWorm.Ordering.WebHooks.Configurations;

internal sealed class WebHooksOptions
{
    public const string SectionName = "WebHooks";

    public bool AllowInsecureHttp { get; set; }

    public bool AllowPrivateNetworks { get; set; }

    [Range(1, 120)]
    public int TimeoutSeconds { get; set; } = 10;

    [Range(1, 168)]
    public int DefaultRotationGracePeriodHours { get; set; } = 24;
}
