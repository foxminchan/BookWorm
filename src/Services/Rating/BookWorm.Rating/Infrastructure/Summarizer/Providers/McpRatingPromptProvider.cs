using ModelContextProtocol;
using ModelContextProtocol.Client;

namespace BookWorm.Rating.Infrastructure.Summarizer.Providers;

internal sealed class McpRatingPromptProvider(McpClient mcpClient) : IRatingPromptProvider
{
    public async Task<ChatMessage> GetSummaryPromptAsync(
        string reviewData,
        CancellationToken cancellationToken
    )
    {
        var prompt = await mcpClient.GetPromptAsync(
            "summarize_rating",
            new Dictionary<string, object?> { ["content"] = reviewData },
            cancellationToken: cancellationToken
        );

        return prompt.ToChatMessages().Single();
    }

    public async Task<ChatMessage> GetReductionPromptAsync(
        string partialSummaries,
        string? assessmentFeedback,
        CancellationToken cancellationToken
    )
    {
        var prompt = await mcpClient.GetPromptAsync(
            "reduce_rating_summaries",
            new Dictionary<string, object?>
            {
                ["partialSummaries"] = partialSummaries,
                ["assessmentFeedback"] = assessmentFeedback,
            },
            cancellationToken: cancellationToken
        );

        return prompt.ToChatMessages().Single();
    }
}
