using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace BookWorm.Notification.IntegrationTests;

internal sealed class MailPitClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<MailPitMessageSummary>> GetMessagesAsync(
        CancellationToken cancellationToken = default
    )
    {
        var response = await httpClient.GetFromJsonAsync<MailPitMessagesResponse>(
            "/api/v1/messages",
            cancellationToken
        );

        return response?.Messages ?? [];
    }

    public async Task<MailPitMessageSummary?> FindMessageForRecipientAndSubjectAsync(
        string recipientEmail,
        string subjectContains,
        CancellationToken cancellationToken = default
    )
    {
        var messages = await GetMessagesAsync(cancellationToken);

        return messages.FirstOrDefault(m =>
            m.To.Any(t =>
                string.Equals(t.Address, recipientEmail, StringComparison.OrdinalIgnoreCase)
            ) && m.Subject.Contains(subjectContains, StringComparison.OrdinalIgnoreCase)
        );
    }

    public async Task<int> CountMessagesForRecipientAsync(
        string recipientEmail,
        CancellationToken cancellationToken = default
    )
    {
        var messages = await GetMessagesAsync(cancellationToken);

        return messages.Count(m =>
            m.To.Any(t =>
                string.Equals(t.Address, recipientEmail, StringComparison.OrdinalIgnoreCase)
            )
        );
    }
}

internal sealed record MailPitMessagesResponse(
    [property: JsonPropertyName("total")] int Total,
    [property: JsonPropertyName("messages")] List<MailPitMessageSummary> Messages
);

internal sealed record MailPitMessageSummary(
    [property: JsonPropertyName("ID")] string Id,
    [property: JsonPropertyName("Subject")] string Subject,
    [property: JsonPropertyName("To")] List<MailPitAddress> To
);

internal sealed record MailPitAddress(
    [property: JsonPropertyName("Name")] string? Name,
    [property: JsonPropertyName("Address")] string Address
);
