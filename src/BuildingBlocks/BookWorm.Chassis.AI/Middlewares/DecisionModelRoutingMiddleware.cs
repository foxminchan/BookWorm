using System.ComponentModel;
using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Middlewares;

public enum ModelRoute : byte
{
    [Description("Short, routine requests where a quick, lower-cost response is enough.")]
    Fast = 0,

    [Description(
        "Requests that need multi-step analysis, tool orchestration, comparisons, or careful planning."
    )]
    Primary = 1,
}

public sealed record ModelRoutingOptions
{
    public double FastProbabilityThreshold { get; init; } = 0.6;

    public int MaxContextMessages { get; init; } = 6;

    public ModelRoute FallbackRoute { get; init; } = ModelRoute.Primary;

    internal void Validate()
    {
        if (double.IsNaN(FastProbabilityThreshold) || FastProbabilityThreshold is < 0.0 or > 1.0)
        {
            throw new InvalidOperationException(
                $"{nameof(FastProbabilityThreshold)} ({FastProbabilityThreshold}) must be between 0.0 and 1.0."
            );
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(MaxContextMessages, 1);
    }
}

public static class DecisionModelRoutingMiddlewareExtensions
{
    private static readonly DecisionDefinition<RouteDecision> _routeDecision =
        DecisionDefinition<RouteDecision>.Create(builder =>
            builder.Choice(decision => decision.Route)
        );

    /// <summary>
    ///     Creates a <see cref="RoutingChatClient" /> that uses <see cref="IDecisionClient" /> to route
    ///     each call between <paramref name="fastClient" /> and <paramref name="primaryClient" />.
    /// </summary>
    /// <param name="services">The DI service provider used to resolve <see cref="IDecisionClient" />.</param>
    /// <param name="fastClient">The lower-cost chat client used for routine turns.</param>
    /// <param name="primaryClient">The primary chat client used for complex turns and fallbacks.</param>
    /// <param name="options">Optional routing thresholds and context window settings.</param>
    /// <returns>A <see cref="RoutingChatClient" /> selecting between the two clients per request.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="services" />, <paramref name="fastClient" />, or <paramref name="primaryClient" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     If <paramref name="fastClient" /> and <paramref name="primaryClient" /> are the same reference,
    ///     <paramref name="primaryClient" /> is returned directly without invoking <see cref="IDecisionClient" />.
    ///     On non-cancellation decision errors, the router falls back to <see cref="ModelRoutingOptions.FallbackRoute" />.
    /// </remarks>
    public static IChatClient CreateDecisionRoutingChatClient(
        IServiceProvider services,
        IChatClient fastClient,
        IChatClient primaryClient,
        ModelRoutingOptions? options = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(fastClient);
        ArgumentNullException.ThrowIfNull(primaryClient);

        if (ReferenceEquals(fastClient, primaryClient))
        {
            return primaryClient;
        }

        var decisionClient = services.GetRequiredService<IDecisionClient>();
        return CreateDecisionRoutingChatClient(decisionClient, fastClient, primaryClient, options);
    }

    /// <summary>
    ///     Creates a <see cref="RoutingChatClient" /> that uses the supplied <paramref name="decisionClient" />
    ///     to route each call between <paramref name="fastClient" /> and <paramref name="primaryClient" />.
    /// </summary>
    /// <param name="decisionClient">The decision client used to classify turn complexity.</param>
    /// <param name="fastClient">The lower-cost chat client used for routine turns.</param>
    /// <param name="primaryClient">The primary chat client used for complex turns and fallbacks.</param>
    /// <param name="options">Optional routing thresholds and context window settings.</param>
    /// <returns>A <see cref="RoutingChatClient" /> selecting between the two clients per request.</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="decisionClient" />, <paramref name="fastClient" />, or <paramref name="primaryClient" /> is
    ///     <see langword="null" />.
    /// </exception>
    /// <remarks>
    ///     Requires the probability of <see cref="ModelRoute.Fast" /> to meet or exceed
    ///     <see cref="ModelRoutingOptions.FastProbabilityThreshold" /> before selecting <paramref name="fastClient" />.
    /// </remarks>
    public static IChatClient CreateDecisionRoutingChatClient(
        IDecisionClient decisionClient,
        IChatClient fastClient,
        IChatClient primaryClient,
        ModelRoutingOptions? options = null
    )
    {
        ArgumentNullException.ThrowIfNull(decisionClient);
        ArgumentNullException.ThrowIfNull(fastClient);
        ArgumentNullException.ThrowIfNull(primaryClient);

        if (ReferenceEquals(fastClient, primaryClient))
        {
            return primaryClient;
        }

        var resolvedOptions = options ?? new ModelRoutingOptions();
        resolvedOptions.Validate();

        return RoutingChatClient.Create(
            async (context, cancellationToken) =>
            {
                var state = BuildRoutingState(context.Messages, resolvedOptions.MaxContextMessages);
                if (string.IsNullOrWhiteSpace(state))
                {
                    return SelectClient(resolvedOptions.FallbackRoute, fastClient, primaryClient);
                }

                try
                {
                    var decision = await decisionClient.GetDecisionAsync(
                        state,
                        _routeDecision,
                        cancellationToken: cancellationToken
                    );

                    var distribution = decision.GetChoiceDistribution(static result =>
                        result.Route
                    );
                    var fastProbability = distribution.TryGetValue(ModelRoute.Fast, out var value)
                        ? value
                        : 0.0;

                    var route =
                        decision.Result.Route == ModelRoute.Fast
                        && fastProbability >= resolvedOptions.FastProbabilityThreshold
                            ? ModelRoute.Fast
                            : ModelRoute.Primary;

                    return SelectClient(route, fastClient, primaryClient);
                }
                catch (Exception ex)
                    when (ex is not OperationCanceledException
                        || !cancellationToken.IsCancellationRequested
                    )
                {
                    return SelectClient(resolvedOptions.FallbackRoute, fastClient, primaryClient);
                }
            }
        );
    }

    private static IChatClient SelectClient(
        ModelRoute route,
        IChatClient fastClient,
        IChatClient primaryClient
    )
    {
        return route == ModelRoute.Fast ? fastClient : primaryClient;
    }

    private static string BuildRoutingState(
        IEnumerable<ChatMessage> messages,
        int maxContextMessages
    )
    {
        var messageList = messages as IReadOnlyList<ChatMessage> ?? [.. messages];
        List<ChatMessage> relevant = [with(Math.Min(messageList.Count, maxContextMessages))];

        for (var i = messageList.Count - 1; i >= 0 && relevant.Count < maxContextMessages; i--)
        {
            var message = messageList[i];
            if (message.Role == ChatRole.System || string.IsNullOrWhiteSpace(message.Text))
            {
                continue;
            }

            relevant.Add(message);
        }

        if (relevant.Count == 0)
        {
            return string.Empty;
        }

        relevant.Reverse();

        var sb = new StringBuilder();
        foreach (var message in relevant)
        {
            if (sb.Length > 0)
            {
                sb.AppendLine();
            }

            sb.Append(message.Role.Value).Append(": ").Append(message.Text);
        }

        return sb.ToString();
    }

    private sealed record RouteDecision(
        [Description("Which model tier should handle the latest user request?")] ModelRoute Route
    );
}
