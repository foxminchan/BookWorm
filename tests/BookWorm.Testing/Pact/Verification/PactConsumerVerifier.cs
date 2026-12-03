using System.Net.Mime;
using System.Text.Json;
using BookWorm.Testing.Pact.Configuration;
using BookWorm.Testing.Pact.Messaging;
using PactNet;

namespace BookWorm.Testing.Pact.Verification;

internal sealed class PactConsumerVerifier(PactOptions options)
{
    public Task VerifyAsync<T>(
        string consumer,
        string provider,
        T expectedMessage,
        Func<T, Task> consume,
        string? providerState = null,
        string? scenario = null
    )
    {
        ArgumentNullException.ThrowIfNull(expectedMessage);
        ArgumentNullException.ThrowIfNull(consume);

        var messageType = PactMessageConventions.GetMessageType(expectedMessage.GetType());
        var description = PactMessageConventions.GetMessageDescription(messageType, scenario);
        var pact = PactNet
            .Pact.V4(consumer, provider, options.CreatePactConfig())
            .WithMessageInteractions();

        var builder = pact.ExpectsToReceive(description);
        if (!string.IsNullOrWhiteSpace(providerState))
        {
            builder = builder.Given(providerState);
        }

        return builder
            .WithMetadata("contentType", MediaTypeNames.Application.Json)
            .WithMetadata("type", messageType)
            .WithMetadata("source", PactMessageConventions.GetMessageSource(provider))
            .WithJsonContent(
                PactTypeMatcher.Create(
                    JsonSerializer.SerializeToElement(expectedMessage, options.MessageJsonOptions)
                )
            )
            .VerifyAsync(consume);
    }
}
