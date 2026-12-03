using System.Reflection;
using System.Text.Json;
using Wolverine.Attributes;

namespace BookWorm.Testing.Pact.Messaging;

internal static class PactMessageConventions
{
    public static string GetMessageType(Type messageType)
    {
        return messageType.GetCustomAttribute<MessageIdentityAttribute>()?.Alias
            ?? messageType.FullName
            ?? messageType.Name;
    }

    public static string GetMessageDescription(string messageType, string? scenario = null)
    {
        return string.IsNullOrWhiteSpace(scenario)
            ? $"{messageType} message"
            : $"{messageType} message ({scenario})";
    }

    public static string GetMessageSource(string provider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);

        var kebabCase = JsonNamingPolicy.KebabCaseLower.ConvertName($"BookWorm.{provider}");

        return $"urn:bookworm:{kebabCase}";
    }
}
