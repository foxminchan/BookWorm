using System.ComponentModel.DataAnnotations;

namespace BookWorm.ServiceDefaults.Cors;

[OptionsValidator]
internal sealed partial class CorsSettings : IValidateOptions<CorsSettings>
{
    public const string ConfigurationSection = "Cors";

    [Required]
    [MinLength(1)]
    public string[] Origins { get; init; } = [];

    [Required]
    [MinLength(1)]
    public string[] Headers { get; init; } = [];

    [Required]
    [MinLength(1)]
    public string[] Methods { get; init; } = [];

    public string[] ExposedHeaders { get; init; } = [];

    [Range(0, int.MaxValue)]
    public int? MaxAge { get; init; }

    public bool AllowCredentials { get; init; }
}
