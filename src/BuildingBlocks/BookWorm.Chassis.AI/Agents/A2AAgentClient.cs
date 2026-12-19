using A2A;
using A2A.Grpc;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.A2A;

namespace BookWorm.Chassis.AI.Agents;

internal sealed class A2AAgentClient(Uri baseUri)
{
    static A2AAgentClient()
    {
        A2AGrpcClientRegistration.Register();
    }

    /// <summary>
    ///     Creates an <see cref="AIAgent" /> that calls the remote agent over the A2A gRPC binding.
    /// </summary>
    /// <param name="agentName">The name of the remote agent.</param>
    /// <param name="httpClient">
    ///     The HTTP client used for the gRPC channel. Authentication must be applied per request
    ///     (for example with a delegating handler), because the returned agent is long-lived.
    /// </param>
    /// <returns>An <see cref="AIAgent" /> configured to invoke the remote agent over A2A gRPC.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="httpClient" /> is <see langword="null" />.</exception>
    public AIAgent GetAIAgent(string agentName, HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);

        AgentCard card = new()
        {
            Name = agentName,
            SupportedInterfaces =
            [
                new() { Url = baseUri.ToString(), ProtocolBinding = ProtocolBindingNames.Grpc },
            ],
        };

        A2AAgentOptions agentOptions = new()
        {
            AllowAgentCardHostsInsecureHttp = string.Equals(
                baseUri.Scheme,
                Uri.UriSchemeHttp,
                StringComparison.OrdinalIgnoreCase
            ),
        };

        return card.AsAIAgent(
            [baseUri.Authority],
            agentOptions,
            httpClient,
            new() { PreferredBindings = [ProtocolBindingNames.Grpc] }
        );
    }
}
