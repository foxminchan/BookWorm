using System.Text.Json.Serialization;
using BookWorm.Testing.Pact.Configuration;
using BookWorm.Testing.Pact.Messaging;
using BookWorm.Testing.Pact.Verification;

namespace BookWorm.Testing.Pact;

public sealed class PactTestHelper
{
    private readonly PactConsumerVerifier _consumerVerifier;
    private readonly PactProviderVerifier _providerVerifier;

    public PactTestHelper(JsonSerializerContext messageJsonContext)
    {
        var options = new PactOptions(messageJsonContext);
        _consumerVerifier = new(options);
        _providerVerifier = new(options);
    }

    public static string GetMessageDescription<T>(string? scenario = null)
    {
        var messageType = PactMessageConventions.GetMessageType(typeof(T));
        return PactMessageConventions.GetMessageDescription(messageType, scenario);
    }

    public Task VerifyConsumerMessageAsync<T>(
        string consumer,
        string provider,
        T expectedMessage,
        Func<T, Task> consume,
        string? providerState = null,
        string? scenario = null
    )
    {
        return _consumerVerifier.VerifyAsync(
            consumer,
            provider,
            expectedMessage,
            consume,
            providerState,
            scenario
        );
    }

    public Task VerifyConsumerMessageAsync<T>(
        string consumer,
        string provider,
        T expectedMessage,
        string? providerState = null,
        string? scenario = null
    )
    {
        return _consumerVerifier.VerifyAsync(
            consumer,
            provider,
            expectedMessage,
            static _ => Task.CompletedTask,
            providerState,
            scenario
        );
    }

    public void VerifyProviderMessages(
        string provider,
        IReadOnlyDictionary<string, Func<object>> messageFactories
    )
    {
        _providerVerifier.Verify(provider, messageFactories);
    }
}
