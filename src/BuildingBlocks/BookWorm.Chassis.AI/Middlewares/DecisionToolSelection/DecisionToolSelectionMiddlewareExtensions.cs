using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.AI.Middlewares.DecisionToolSelection;

public static class DecisionToolSelectionMiddlewareExtensions
{
    extension(ChatClientBuilder builder)
    {
        /// <summary>
        ///     Adds decision-based tool selection middleware to the chat client pipeline,
        ///     using <see cref="IDecisionClient" /> to filter <see cref="ChatOptions.Tools" /> per request.
        /// </summary>
        /// <param name="sp">The DI service provider used to resolve <see cref="IDecisionClient" />.</param>
        /// <param name="options">Optional configuration for tool selection thresholds and context.</param>
        /// <returns>The <see cref="ChatClientBuilder" /> so that additional calls can be chained.</returns>
        public ChatClientBuilder UseDecisionToolSelection(
            IServiceProvider sp,
            DecisionToolSelectionOptions? options = null
        )
        {
            ArgumentNullException.ThrowIfNull(sp);

            var decisionClient = sp.GetRequiredService<IDecisionClient>();
            var logger = sp.GetService<ILoggerFactory>()
                ?.CreateLogger(typeof(DecisionToolSelectionMiddleware).FullName!);

            return DecisionToolSelectionMiddleware.UseDecisionToolSelection(
                builder,
                decisionClient,
                options,
                logger
            );
        }
    }
}
