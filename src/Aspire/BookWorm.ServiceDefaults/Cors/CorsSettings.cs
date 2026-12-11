using System.ComponentModel.DataAnnotations;

namespace BookWorm.ServiceDefaults.Cors;

[OptionsValidator]
internal sealed partial class CorsSettings : IValidateOptions<CorsSettings>
{
    public const string ConfigurationSection = "Cors";

    [Required]
    public string[] Origins { get; init; } = [];

    [Required]
    public string[] Headers { get; init; } = [];

    [Required]
    public string[] Methods { get; init; } = [];

    public string[] ExposedHeaders { get; init; } = [];

    [Range(0, int.MaxValue)]
    public int? MaxAge { get; init; }

    public bool AllowCredentials { get; init; }
}
