using System.Runtime.CompilerServices;
using BookWorm.Chassis.AI.Middlewares.Guardrail;
using BookWorm.Chassis.AI.Presidio;
using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Middlewares.PII;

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
        List<WorkItem> workItems = [];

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

            for (
                var contentIndex = 0;
                contentIndex < anonymizedMessage.Contents.Count;
                contentIndex++
            )
            {
                if (anonymizedMessage.Contents[contentIndex] is TextContent textContent)
                {
                    workItems.Add(new(i, contentIndex, textContent));
                }
            }
        }

        switch (workItems.Count)
        {
            case 0:
                return result;
            case 1:
            {
                var (messageIndex, contentIndex, content) = workItems[0];
                var anonymizedText = await presidioService.AnonymizeAsync(
                    content.Text,
                    cancellationToken
                );
                result[messageIndex].Contents[contentIndex] = GuardrailMiddleware.CreateTextContent(
                    content,
                    anonymizedText
                );
                return result;
            }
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

    private readonly record struct WorkItem(
        int MessageIndex,
        int ContentIndex,
        TextContent Content
    );
}
