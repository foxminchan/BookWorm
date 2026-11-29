using System.ComponentModel.DataAnnotations;

namespace BookWorm.ServiceDefaults.Kestrel;

[OptionsValidator]
internal sealed partial class ForwardedHeadersSettings : IValidateOptions<ForwardedHeadersSettings>
{
    public const string ConfigurationSection = "ForwardedHeaders";

    [Range(1, 10)]
    public int ForwardLimit { get; set; } = 1;

    public IList<string> KnownProxies { get; } = [];

    public IList<string> KnownIPNetworks { get; } = [];
}
