using BookWorm.Chassis.Utilities.Configurations;
using Microsoft.OpenApi;

namespace BookWorm.Ordering.Configurations;

[ExcludeFromCodeCoverage]
internal sealed class OrderingAppSettings : AppSettings
{
    public override OpenApiInfo? OpenApi { get; set; } =
        new()
        {
            Title = "Ordering Service API",
            Summary =
                "A service responsible for managing the order lifecycle for the BookWorm platform",
            Description =
                "Orchestrates the entire order lifecycle, from creation to completion or cancellation, for the BookWorm platform",
            Contact = new()
            {
                Name = "BookWorm Engineering",
                Email = "engineering@bookworm.com",
                Url = new("https://github.com/foxminchan"),
            },
            License = new() { Name = "MIT", Url = new("https://opensource.org/licenses/MIT") },
        };
}
