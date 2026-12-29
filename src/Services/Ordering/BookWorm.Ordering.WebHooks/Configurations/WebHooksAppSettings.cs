using BookWorm.Chassis.Utilities.Configurations;
using Microsoft.OpenApi;

namespace BookWorm.Ordering.WebHooks.Configurations;

[ExcludeFromCodeCoverage]
internal sealed class WebHooksAppSettings : AppSettings
{
    public override OpenApiInfo? OpenApi { get; set; } =
        new()
        {
            Title = "Ordering WebHooks Service API",
            Summary =
                "A service responsible for managing partner webhook subscriptions and delivering order lifecycle events",
            Description =
                "Manages outbound order webhook subscriptions, Standard Webhooks HMAC-SHA256 signing, delivery logs, and replay operations for the BookWorm platform",
            Contact = new()
            {
                Name = "BookWorm Engineering",
                Email = "engineering@bookworm.com",
                Url = new("https://github.com/foxminchan"),
            },
            License = new() { Name = "MIT", Url = new("https://opensource.org/licenses/MIT") },
        };
}
