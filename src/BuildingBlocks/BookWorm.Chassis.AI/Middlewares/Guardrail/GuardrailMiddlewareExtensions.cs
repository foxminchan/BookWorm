using Microsoft.Extensions.AI;

namespace BookWorm.Chassis.AI.Middlewares.Guardrail;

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
