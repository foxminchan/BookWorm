using System.ComponentModel.DataAnnotations;

namespace BookWorm.ServiceDefaults.Cors;

[OptionsValidator]
internal sealed partial class CorsSettings : IValidateOptions<CorsSettings>
{
    public const string ConfigurationSection = "Cors";

    [Required]
    [MinLength(1)]
    public IList<string> Origins { get; } = [];

    [Required]
    [MinLength(1)]
    public IList<string> Headers { get; } = [];

    [Required]
    [MinLength(1)]
    public IList<string> Methods { get; } = [];

    public IList<string> ExposedHeaders { get; } = [];

    [Range(0, int.MaxValue)]
    public int? MaxAge { get; init; }

    public bool AllowCredentials { get; init; }
}
