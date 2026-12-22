namespace BookWorm.Rating.Infrastructure.Summarizer.Providers;

internal interface IRatingPromptProvider
{
    /// <summary>
    ///     Builds the prompt message for summarizing a batch of book review entries.
    /// </summary>
    /// <param name="reviewData">Serialized review data to summarize.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The prompt <see cref="ChatMessage" />.</returns>
    Task<ChatMessage> GetSummaryPromptAsync(string reviewData, CancellationToken cancellationToken);

    /// <summary>
    ///     Builds the prompt message for reducing multiple partial summaries into a single final summary.
    /// </summary>
    /// <param name="partialSummaries">The intermediate batch summaries to combine.</param>
    /// <param name="assessmentFeedback">Optional quality feedback used to refine the reduced summary on retry.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The reduction prompt <see cref="ChatMessage" />.</returns>
    Task<ChatMessage> GetReductionPromptAsync(
        string partialSummaries,
        string? assessmentFeedback,
        CancellationToken cancellationToken
    );
}
