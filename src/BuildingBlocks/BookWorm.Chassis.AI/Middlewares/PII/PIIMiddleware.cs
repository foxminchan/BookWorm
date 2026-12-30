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
                switch (anonymizedMessage.Contents[contentIndex])
                {
                    case TextContent textContent:
                        workItems.Add(new(i, contentIndex, textContent, null, textContent.Text));
                        break;
                    case FunctionResultContent { Result: string resultText } resultContent
                        when !string.IsNullOrWhiteSpace(resultText):
                        workItems.Add(new(i, contentIndex, null, resultContent, resultText));
                        break;
                }
            }
        }

        switch (workItems.Count)
        {
            case 0:
                return result;
            case 1:
            {
                var item = workItems[0];
                var anonymizedText = await presidioService.AnonymizeAsync(
                    item.SourceText,
                    cancellationToken
                );
                result[item.MessageIndex].Contents[item.ContentIndex] = CreateAnonymizedContent(
                    item,
                    anonymizedText
                );
                return result;
            }
        }

        var anonymized = new AIContent[workItems.Count];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, workItems.Count),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxConcurrency,
                CancellationToken = cancellationToken,
            },
            async (index, ct) =>
            {
                var item = workItems[index];
                var anonymizedText = await presidioService.AnonymizeAsync(item.SourceText, ct);
                anonymized[index] = CreateAnonymizedContent(item, anonymizedText);
            }
        );

        for (var i = 0; i < workItems.Count; i++)
        {
            var item = workItems[i];
            result[item.MessageIndex].Contents[item.ContentIndex] = anonymized[i];
        }

        return result;
    }

    private static AIContent CreateAnonymizedContent(WorkItem item, string anonymizedText)
    {
        return item.TextContent is not null
            ? GuardrailMiddleware.CreateTextContent(item.TextContent, anonymizedText)
            : GuardrailMiddleware.CreateFunctionResultContent(item.ResultContent!, anonymizedText);
    }

    private readonly record struct WorkItem(
        int MessageIndex,
        int ContentIndex,
        TextContent? TextContent,
        FunctionResultContent? ResultContent,
        string SourceText
    );
}
