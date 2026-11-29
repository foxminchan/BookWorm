using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace BookWorm.Rating.Infrastructure.AI;

internal static partial class RatingOutputGuardrailMiddleware
{
    [GeneratedRegex(
        @"!\[[^\]]*\]\(https?://[^)]+\)|<\s*(?:script|img|iframe)\b[^>]*>|(?:\[/?INST\]|<<SYS>>|<\|im_start\|>\s*system)",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex UnsafeOutputPatternRegex();

    public static async Task<ChatResponse> InvokeAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        IChatClient innerChatClient,
        CancellationToken cancellationToken
    )
    {
        var response = await innerChatClient.GetResponseAsync(messages, options, cancellationToken);
        SanitizeMessages(response.Messages);
        return response;
    }

    public static async IAsyncEnumerable<ChatResponseUpdate> InvokeStreamingAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        IChatClient innerChatClient,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        var response = await innerChatClient
            .GetStreamingResponseAsync(messages, options, cancellationToken)
            .ToChatResponseAsync(cancellationToken);

        SanitizeMessages(response.Messages);

        foreach (var update in response.ToChatResponseUpdates())
        {
            yield return update;
        }
    }

    private static void SanitizeMessages(IList<ChatMessage> messages)
    {
        foreach (var contents in messages.Select(message => message.Contents))
        {
            for (var i = 0; i < contents.Count; i++)
            {
                if (
                    contents[i] is not TextContent textContent
                    || !UnsafeOutputPatternRegex().IsMatch(textContent.Text)
                )
                {
                    continue;
                }

                var sanitized = UnsafeOutputPatternRegex().Replace(textContent.Text, "[REDACTED]");
                contents[i] = new TextContent(sanitized)
                {
                    Annotations = textContent.Annotations,
                    AdditionalProperties = textContent.AdditionalProperties,
                    RawRepresentation = textContent.RawRepresentation,
                };
            }
        }
    }
}
