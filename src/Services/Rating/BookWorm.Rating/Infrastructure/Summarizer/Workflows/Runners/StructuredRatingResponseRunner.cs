using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Agents.AI;

namespace BookWorm.Rating.Infrastructure.Summarizer.Workflows.Runners;

internal sealed class StructuredRatingResponseRunner(
    AIAgent ratingAgent,
    ILogger<StructuredRatingResponseRunner>? logger = null
)
{
    public async Task<T> RunAsync<T>(
        JsonTypeInfo<T> jsonTypeInfo,
        ChatMessage message,
        CancellationToken cancellationToken
    )
        where T : class
    {
        JsonException? firstFailure = null;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var session = await ratingAgent.CreateSessionAsync(cancellationToken);

            try
            {
                var response = await ratingAgent.RunAsync<T>(
                    [message],
                    session,
                    jsonTypeInfo.Options,
                    new ChatClientAgentRunOptions
                    {
                        ChatOptions = new() { ToolMode = ChatToolMode.None },
                    },
                    cancellationToken
                );

                return response.Result
                    ?? throw new JsonException("The structured response was null.");
            }
            catch (Exception exception)
                when (exception
                        is JsonException
                            or InvalidOperationException { InnerException: JsonException }
                )
            {
                var jsonFailure =
                    exception as JsonException ?? (JsonException)exception.InnerException!;

                if (attempt != 0)
                {
                    logger?.LogError(
                        jsonFailure,
                        "Rating agent returned invalid structured output for {ResponseType} on retry attempt",
                        typeof(T).Name
                    );

                    throw new InvalidOperationException(
                        "The rating agent returned invalid structured output after one retry.",
                        firstFailure is not null
                            ? new AggregateException(firstFailure, jsonFailure)
                            : jsonFailure
                    );
                }

                logger?.LogWarning(
                    jsonFailure,
                    "Rating agent returned invalid structured output for {ResponseType} on attempt 1; retrying",
                    typeof(T).Name
                );

                firstFailure = jsonFailure;
            }
        }

        throw new InvalidOperationException(
            "The rating agent returned invalid structured output after one retry.",
            firstFailure
        );
    }
}
