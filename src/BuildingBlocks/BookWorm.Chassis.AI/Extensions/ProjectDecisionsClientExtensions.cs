using System.ClientModel.Primitives;
using System.Diagnostics.CodeAnalysis;
using OpenAI.Decisions;

namespace Azure.AI.Extensions.OpenAI;

internal static class ProjectDecisionsClientExtensions
{
    /// <summary>
    ///     Gets a <see cref="DecisionsClient" /> configured for the Foundry resource's OpenAI decisions endpoint.
    /// </summary>
    /// <param name="projectOpenAIClient">The Foundry project OpenAI client.</param>
    /// <returns>
    ///     A <see cref="DecisionsClient" /> that reuses <paramref name="projectOpenAIClient" />'s authenticated pipeline and
    ///     can
    ///     be adapted with <c>Microsoft.Extensions.AI.OpenAIClientExtensions.AsIDecisionClient</c>.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="projectOpenAIClient" /> is <see langword="null" />.</exception>
    [Experimental("OPENAI001")]
    public static DecisionsClient GetProjectDecisionsClient(
        this ProjectOpenAIClient projectOpenAIClient
    )
    {
        ArgumentNullException.ThrowIfNull(projectOpenAIClient);

        var decisionsClient = projectOpenAIClient.GetDecisionsClient();

        return
            decisionsClient.Pipeline is { } pipeline
            && TryGetFoundryResourceEndpoint(decisionsClient.Endpoint) is { } resourceEndpoint
            ? new FoundryResourceDecisionsClient(pipeline, new() { Endpoint = resourceEndpoint })
            : decisionsClient;
    }

    private static Uri? TryGetFoundryResourceEndpoint(Uri? endpoint)
    {
        if (endpoint is not { IsAbsoluteUri: true })
        {
            return null;
        }

        var segments = endpoint.AbsolutePath.Trim('/').Split('/');
        if (
            segments.Length == 5
            && string.Equals(segments[0], "api", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[1], "projects", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrEmpty(segments[2])
            && string.Equals(segments[3], "openai", StringComparison.OrdinalIgnoreCase)
            && string.Equals(segments[4], "v1", StringComparison.OrdinalIgnoreCase)
        )
        {
            return new($"{endpoint.GetLeftPart(UriPartial.Authority)}/openai/v1", UriKind.Absolute);
        }

        return null;
    }

    private sealed class FoundryResourceDecisionsClient(
        ClientPipeline pipeline,
        DecisionsClientOptions options
    ) : DecisionsClient(pipeline, options);
}
