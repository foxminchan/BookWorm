using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace BookWorm.Chassis.Caching;

[OptionsValidator]
internal sealed partial class CachingOptions : IValidateOptions<CachingOptions>
{
    internal const string ConfigurationSection = "Caching";

    [Required]
    [Range(typeof(TimeSpan), "00:00:01", "365.00:00:00")]
    public TimeSpan Expiration { get; set; } = TimeSpan.FromMinutes(30);
}
