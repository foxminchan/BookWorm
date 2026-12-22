namespace BookWorm.Chassis.AI.Search;

public interface ISearch
{
    /// <summary>
    ///     Searches indexed snippets matching the specified query text and keywords.
    /// </summary>
    /// <param name="text">The natural language search query.</param>
    /// <param name="keywords">Keywords to boost or filter matching snippets.</param>
    /// <param name="maxResults">The maximum number of snippets to return.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A read-only list of matching <see cref="TextSnippet" /> results.</returns>
    Task<IReadOnlyList<TextSnippet>> SearchAsync(
        string text,
        ICollection<string> keywords,
        int maxResults = 20,
        CancellationToken cancellationToken = default
    );
}
