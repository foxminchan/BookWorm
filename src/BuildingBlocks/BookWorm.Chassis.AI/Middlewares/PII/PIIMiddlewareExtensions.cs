using BookWorm.Chassis.AI.Presidio;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace BookWorm.Chassis.AI.Middlewares.PII;

public static class PIIMiddlewareExtensions
{
    extension(ChatClientBuilder builder)
    {
        /// <summary>
        ///     Adds PII (Personally Identifiable Information) redaction middleware to the chat client pipeline.
        ///     Resolves <see cref="IPresidioService" /> from the provided <paramref name="sp" /> at build time
        ///     so the service is captured in the middleware closure rather than looked up per-request.
        /// </summary>
        /// <param name="sp">The DI service provider used to resolve <see cref="IPresidioService" />.</param>
        /// <returns>The <see cref="ChatClientBuilder" /> so that additional calls can be chained.</returns>
        public ChatClientBuilder UsePIIMiddleware(IServiceProvider sp)
        {
            var presidioService = sp.GetRequiredService<IPresidioService>();
            return builder.Use(
                PIIMiddleware.Create(presidioService),
                PIIMiddleware.CreateStreaming(presidioService)
            );
        }
    }
}
