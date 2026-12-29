namespace BookWorm.Constants.Aspire;

public static class Services
{
    public const string Basket = "basket";
    public const string Rating = "rating";
    public const string Finance = "finance";
    public const string Gateway = "gateway";
    public const string Catalog = "catalog";
    public const string CatalogIngestion = "catalog-ingestion";
    public const string Ordering = "ordering";
    public const string OrderingWebHooks = "ordering-webhooks";
    public const string Chat = "chat";
    public const string McpTools = "mcptools";
    public const string Scheduler = "scheduler";
    public const string Notification = "notification";

    /// <summary>
    ///     Formats a display client name from a service application name and optional suffix.
    /// </summary>
    /// <param name="application">The application name to capitalize.</param>
    /// <param name="suffix">An optional suffix appended after a space.</param>
    /// <returns>The formatted client display name.</returns>
    public static string ToClientName(string application, string? suffix = null)
    {
        var clientName = char.ToUpperInvariant(application[0]) + application[1..];
        return string.IsNullOrWhiteSpace(suffix) ? clientName : $"{clientName} {suffix}";
    }
}
