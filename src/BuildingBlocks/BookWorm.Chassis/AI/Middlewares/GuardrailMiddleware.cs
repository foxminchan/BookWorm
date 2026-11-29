using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Middlewares;

internal static partial class GuardrailMiddleware
{
    private const string RedactedPlaceholder = "[REDACTED: Safety policy]";
    private const string UntrustedContentOpenTag = "<untrusted-content encoding=\"json\">";
    private const string UntrustedContentCloseTag = "</untrusted-content>";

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
        var normalizedText = StripInvisibleControlCharacters(message.Text);

        var redact =
            (isUntrusted && InjectionPatternRegex().IsMatch(normalizedText))
            || (!isUntrusted && PromptLeakagePatternRegex().IsMatch(normalizedText));

        var shouldWrap = wrapUntrustedContent && isUntrusted;

        var filteredMessage = message.Clone();
        filteredMessage.Contents =
        [
            .. message.Contents.Select(content =>
                FilterContent(content, redact, shouldWrap, wrapUntrustedContent)
            ),
        ];

        return filteredMessage;
    }

    private static AIContent FilterContent(
        AIContent content,
        bool redactMessage,
        bool shouldWrapText,
        bool wrapUntrustedContent
    )
    {
        if (content is TextContent textContent)
        {
            return CreateTextContent(
                textContent,
                GetFilteredText(
                    StripInvisibleControlCharacters(textContent.Text),
                    redactMessage,
                    shouldWrapText
                )
            );
        }

        if (content is not FunctionResultContent functionResult)
        {
            return content;
        }

        var rawText = ExtractFunctionResultText(functionResult.Result);
        if (string.IsNullOrEmpty(rawText))
        {
            return functionResult;
        }

        var normalizedResult = StripInvisibleControlCharacters(rawText);
        var redactResult = redactMessage || InjectionPatternRegex().IsMatch(normalizedResult);

        return CreateFunctionResultContent(
            functionResult,
            GetFilteredText(normalizedResult, redactResult, wrapUntrustedContent)
        );
    }

    internal static string? ExtractFunctionResultText(object? result)
    {
        return result switch
        {
            null => null,
            string text => text,
            JsonElement element => element.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                JsonValueKind.String => element.GetString(),
                _ => element.GetRawText(),
            },
            _ => result.ToString(),
        };
    }

    internal static FunctionResultContent CreateFunctionResultContent(
        FunctionResultContent original,
        object? result
    )
    {
        return new(original.CallId, result)
        {
            Exception = original.Exception,
            Annotations = original.Annotations,
            AdditionalProperties = original.AdditionalProperties,
        };
    }

    private static string StripInvisibleControlCharacters(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var sb = new StringBuilder(input.Length);
        foreach (
            var rune in from rune in input.EnumerateRunes()
            let v = rune.Value
            let isHidden = v
                is >= 0xE0000
                    and <= 0xE007F
                    or 0x200B
                    or 0x200C
                    or 0x200D
                    or 0x2060
                    or 0xFEFF
                    or >= 0x202A
                    and <= 0x202E
                    or >= 0x2066
                    and <= 0x2069
            where !isHidden
            select rune
        )
        {
            sb.Append(rune);
        }

        return sb.ToString();
    }

    private static string GetFilteredText(string text, bool redact, bool wrap)
    {
        if (redact)
        {
            return RedactedPlaceholder;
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
            {UntrustedContentOpenTag}
            {serialized}
            {UntrustedContentCloseTag}
            """;
    }

    internal static string SanitizeUntrustedText(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var normalized = StripInvisibleControlCharacters(input);
        return InjectionPatternRegex().IsMatch(normalized) ? RedactedPlaceholder : normalized;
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

public static class GuardrailSanitizer
{
    public static string? SanitizeUntrustedText(string? text)
    {
        return text is null ? null : GuardrailMiddleware.SanitizeUntrustedText(text);
    }
}

public static class GuardrailMiddlewareExtensions
{
    extension(ChatClientBuilder builder)
    {
        /// <summary>
        ///     Registers the guardrail middleware in the chat client pipeline to filter disallowed content.
        /// </summary>
        /// <returns>The configured <see cref="ChatClientBuilder" /> instance for fluent chaining.</returns>
        public ChatClientBuilder UseGuardrailMiddleware()
        {
            return builder.Use(
                GuardrailMiddleware.InvokeAsync,
                GuardrailMiddleware.InvokeStreamingAsync
            );
        }
    }
}

[JsonSerializable(typeof(string))]
internal sealed partial class TextContentSerializationContext : JsonSerializerContext;
