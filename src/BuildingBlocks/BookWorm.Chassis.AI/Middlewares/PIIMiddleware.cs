using System.Runtime.CompilerServices;
using BookWorm.Chassis.AI.Presidio;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Middlewares;

internal static class PIIMiddleware
{
    private const int MaxConcurrency = 8;

    public static Func<
        IEnumerable<ChatMessage>,
        ChatOptions?,
        IChatClient,
        CancellationToken,
        Task<ChatResponse>
    > Create(IPresidioService presidioService)
    {
        return async (messages, options, innerChatClient, cancellationToken) =>
        {
            var filteredMessages = await FilterMessagesAsync(
                presidioService,
                messages,
                cancellationToken
            );

            var response = await innerChatClient.GetResponseAsync(
                filteredMessages,
                options,
                cancellationToken
            );

            response.Messages = await FilterMessagesAsync(
                presidioService,
                response.Messages,
                cancellationToken
            );

            return response;
        };
    }

    public static Func<
        IEnumerable<ChatMessage>,
        ChatOptions?,
        IChatClient,
        CancellationToken,
        IAsyncEnumerable<ChatResponseUpdate>
    > CreateStreaming(IPresidioService presidioService)
    {
        return InvokeStreamingAsync;

        async IAsyncEnumerable<ChatResponseUpdate> InvokeStreamingAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options,
            IChatClient innerChatClient,
            [EnumeratorCancellation] CancellationToken cancellationToken
        )
        {
            var filteredMessages = await FilterMessagesAsync(
                presidioService,
                messages,
                cancellationToken
            );
            var response = await innerChatClient
                .GetStreamingResponseAsync(filteredMessages, options, cancellationToken)
                .ToChatResponseAsync(cancellationToken);

            response.Messages = await FilterMessagesAsync(
                presidioService,
                response.Messages,
                cancellationToken
            );

            foreach (var update in response.ToChatResponseUpdates())
            {
                yield return update;
            }
        }
    }

    private static async Task<IList<ChatMessage>> FilterMessagesAsync(
        IPresidioService presidioService,
        IEnumerable<ChatMessage> messages,
        CancellationToken cancellationToken
    )
    {
        var messageList = messages as IReadOnlyList<ChatMessage> ?? [.. messages];
        if (messageList.Count == 0)
        {
            return [];
        }

        var result = new ChatMessage[messageList.Count];
        List<(int MessageIndex, int ContentIndex, TextContent Content)> workItems = [];

        for (var i = 0; i < messageList.Count; i++)
        {
            var message = messageList[i];
            if (message.Role == ChatRole.System)
            {
                result[i] = message;
                continue;
            }

            var anonymizedMessage = message.Clone();
            anonymizedMessage.Contents = [.. message.Contents];
            result[i] = anonymizedMessage;

            for (var j = 0; j < anonymizedMessage.Contents.Count; j++)
            {
                if (anonymizedMessage.Contents[j] is TextContent textContent)
                {
                    workItems.Add((i, j, textContent));
                }
            }
        }

        if (workItems.Count == 0)
        {
            return result;
        }

        if (workItems.Count == 1)
        {
            var item = workItems[0];
            var anonymizedText = await presidioService.AnonymizeAsync(
                item.Content.Text,
                cancellationToken
            );
            result[item.MessageIndex].Contents[item.ContentIndex] =
                GuardrailMiddleware.CreateTextContent(item.Content, anonymizedText);
            return result;
        }

        var anonymized = new TextContent[workItems.Count];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, workItems.Count),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxConcurrency,
                CancellationToken = cancellationToken,
            },
            async (index, ct) =>
            {
                var (_, _, content) = workItems[index];
                var anonymizedText = await presidioService.AnonymizeAsync(content.Text, ct);
                anonymized[index] = GuardrailMiddleware.CreateTextContent(content, anonymizedText);
            }
        );

        for (var i = 0; i < workItems.Count; i++)
        {
            var (messageIndex, contentIndex, _) = workItems[i];
            result[messageIndex].Contents[contentIndex] = anonymized[i];
        }

        return result;
    }
}

public static class PIIMiddlewareExtensions
{
    extension(ChatClientBuilder builder)
    {
        /// <summary>
        ///     Adds PII (Personally Identifiable Information) redaction middleware to the chat client pipeline.
        ///     Resolves <see cref="IPresidioService" /> from the provided <paramref name="sp" /> at build time
        ///     so the service is captured in the middleware closure rather than looked up per-request.
        /// </summary>
        /// <param name="sp">The DI service provider used to resolve <see cref="IPresidioService" />.</param>
        /// <returns>The <see cref="ChatClientBuilder" /> so that additional calls can be chained.</returns>
        public ChatClientBuilder UsePIIMiddleware(IServiceProvider sp)
        {
            var presidioService = sp.GetRequiredService<IPresidioService>();
            return builder.Use(
                PIIMiddleware.Create(presidioService),
                PIIMiddleware.CreateStreaming(presidioService)
            );
        }
    }
}
