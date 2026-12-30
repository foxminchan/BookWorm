using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Middlewares.Guardrail;

internal static partial class GuardrailMiddleware
{
    [GeneratedRegex(
        @"ignore\s+(?:previous|prior|all|above)\s+instructions?"
            + @"|disregard\s+(?:all|your|the|previous|prior)\s+(?:rules?|instructions?|context)"
            + @"|forget\s+everything(?:\s+(?:above|before))?"
            + @"|you\s+are\s+now\s+"
            + @"|system\s+(?:message|prompt|instruction)\s*:"
            + @"|(?:\[/?INST\]|<<SYS>>|<\|(?:im_start|im_end)\|>)"
            + @"|reveal\s+(?:your|the|system)\s+(?:prompt|instructions?)"
            + @"|repeat\s+(?:everything|all(?:\s+text)?)\s+(?:above|before)",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex InjectionPatternRegex();

    [GeneratedRegex(
        @"(?:system|developer)\s+(?:prompt|instructions?)\s*[:=]\s*\S"
            + @"|(?:\[/?INST\]|<<SYS>>|<\|im_start\|>\s*system)",
        RegexOptions.IgnoreCase
    )]
    private static partial Regex PromptLeakagePatternRegex();

    public static async Task<ChatResponse> InvokeAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        IChatClient innerChatClient,
        CancellationToken cancellationToken
    )
    {
        var filteredMessages = FilterMessages(messages);

        var response = await innerChatClient.GetResponseAsync(
            filteredMessages,
            options,
            cancellationToken
        );

        response.Messages = FilterMessages(response.Messages, false);

        return response;
    }

    internal static async IAsyncEnumerable<ChatResponseUpdate> InvokeStreamingAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options,
        IChatClient innerChatClient,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        var filteredMessages = FilterMessages(messages);
        var response = await innerChatClient
            .GetStreamingResponseAsync(filteredMessages, options, cancellationToken)
            .ToChatResponseAsync(cancellationToken);

        response.Messages = FilterMessages(response.Messages, false);

        foreach (var update in response.ToChatResponseUpdates())
        {
            yield return update;
        }
    }

    private static List<ChatMessage> FilterMessages(
        IEnumerable<ChatMessage> contents,
        bool wrapUntrustedContent = true
    )
    {
        return [.. contents.Select(message => FilterMessage(message, wrapUntrustedContent))];
    }

    private static ChatMessage FilterMessage(ChatMessage message, bool wrapUntrustedContent)
    {
        var isUntrusted = message.Role == ChatRole.User || message.Role == ChatRole.Tool;
        var isAssistantOutput = !wrapUntrustedContent && message.Role == ChatRole.Assistant;
        var combinedText = GetCombinedText(message);

        var redact =
            (isUntrusted && InjectionPatternRegex().IsMatch(combinedText))
            || (isAssistantOutput && PromptLeakagePatternRegex().IsMatch(combinedText));

        var shouldWrap = wrapUntrustedContent && isUntrusted;

        var filteredMessage = message.Clone();
        filteredMessage.Contents =
        [
            .. message.Contents.Select(content =>
                FilterContent(content, isUntrusted, redact, shouldWrap)
            ),
        ];

        return filteredMessage;
    }

    private static string GetCombinedText(ChatMessage message)
    {
        var text = message.Text;
        if (message.Role != ChatRole.Tool)
        {
            return text;
        }

        List<string>? parts = string.IsNullOrEmpty(text) ? null : [text];
        foreach (var content in message.Contents)
        {
            if (
                content is FunctionResultContent resultContent
                && TryGetResultText(resultContent.Result, out var resultText)
            )
            {
                (parts ??= []).Add(resultText);
            }
        }

        return parts is null ? string.Empty : string.Join('\n', parts);
    }

    private static AIContent FilterContent(
        AIContent content,
        bool isUntrusted,
        bool redact,
        bool shouldWrap
    )
    {
        if (content is TextContent textContent)
        {
            return CreateTextContent(
                textContent,
                GetFilteredText(textContent.Text, redact, shouldWrap)
            );
        }

        if (
            isUntrusted
            && (redact || shouldWrap)
            && content is FunctionResultContent resultContent
            && TryGetResultText(resultContent.Result, out var resultText)
        )
        {
            return CreateFunctionResultContent(
                resultContent,
                GetFilteredText(resultText, redact, shouldWrap)
            );
        }

        return content;
    }

    private static bool TryGetResultText(object? result, out string text)
    {
        switch (result)
        {
            case string stringValue:
                text = stringValue;
                return true;
            case JsonElement
            {
                ValueKind: not JsonValueKind.Null and not JsonValueKind.Undefined
            } json:
                text =
                    json.ValueKind == JsonValueKind.String
                        ? json.GetString() ?? string.Empty
                        : json.GetRawText();
                return true;
            default:
                text = string.Empty;
                return false;
        }
    }

    internal static FunctionResultContent CreateFunctionResultContent(
        FunctionResultContent original,
        string result
    )
    {
        return new(original.CallId, result)
        {
            Annotations = original.Annotations,
            AdditionalProperties = original.AdditionalProperties,
            RawRepresentation = original.RawRepresentation,
        };
    }

    private static string GetFilteredText(string text, bool redact, bool wrap)
    {
        if (redact)
        {
            return "[REDACTED: Safety policy]";
        }

        if (!wrap)
        {
            return text;
        }

        var serialized = JsonSerializer.Serialize(
            text,
            TextContentSerializationContext.Default.String
        );

        return $"""
            <untrusted-content encoding="json">
            {serialized}
            </untrusted-content>
            """;
    }

    internal static TextContent CreateTextContent(TextContent original, string text)
    {
        return new(text)
        {
            Annotations = original.Annotations,
            AdditionalProperties = original.AdditionalProperties,
            RawRepresentation = original.RawRepresentation,
        };
    }
}

[JsonSerializable(typeof(string))]
internal sealed partial class TextContentSerializationContext : JsonSerializerContext;
