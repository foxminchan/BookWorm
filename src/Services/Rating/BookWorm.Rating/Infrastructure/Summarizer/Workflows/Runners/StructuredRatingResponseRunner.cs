using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Agents.AI;

namespace BookWorm.Rating.Infrastructure.Summarizer.Workflows.Runners;

internal sealed class StructuredRatingResponseRunner(AIAgent ratingAgent)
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
                    throw new InvalidOperationException(
                        "The rating agent returned invalid structured output after one retry.",
                        firstFailure
                    );
                }

                firstFailure = jsonFailure;
            }
        }

        throw new InvalidOperationException(
            "The rating agent returned invalid structured output after one retry.",
            firstFailure
        );
    }
}
