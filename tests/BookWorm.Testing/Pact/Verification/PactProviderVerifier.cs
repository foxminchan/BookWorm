using System.Net.Mime;
using BookWorm.Testing.Pact.Configuration;
using BookWorm.Testing.Pact.Messaging;
using PactNet.Verifier;

namespace BookWorm.Testing.Pact.Verification;

internal sealed class PactProviderVerifier(PactOptions options)
{
    public void Verify(string provider, IReadOnlyDictionary<string, Func<object>> messageFactories)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentNullException.ThrowIfNull(messageFactories);

        var pactDirectory = PactDirectoryResolver.GetPactDirectory();
        var pactFiles = Directory.GetFiles(pactDirectory, $"*-{provider}.json");

        if (pactFiles.Length == 0)
        {
            throw new FileNotFoundException(
                $"No Pact files found for provider '{provider}' in '{pactDirectory}'."
            );
        }

        foreach (var pactFile in pactFiles.OrderBy(static path => path, StringComparer.Ordinal))
        {
            using var verifier = new PactVerifier(provider);
            verifier
                .WithMessages(
                    scenarios =>
                    {
                        foreach (var (description, messageFactory) in messageFactories)
                        {
                            scenarios.Add(description, builder =>
                            {
                                var message = messageFactory();
                                ArgumentNullException.ThrowIfNull(message);

                                var messageType = PactMessageConventions.GetMessageType(
                                    message.GetType()
                                );

                                builder
                                    .WithMetadata(
                                        new PactMessageMetadata(
                                            MediaTypeNames.Application.Json,
                                            messageType,
                                            PactMessageConventions.GetMessageSource(provider)
                                        )
                                    )
                                    .WithContent(() => message, options.MessageJsonOptions);
                            });
                        }
                    },
                    options.ProviderJsonSettings
                )
                .WithFileSource(new(pactFile))
                .Verify();
        }
    }
}
