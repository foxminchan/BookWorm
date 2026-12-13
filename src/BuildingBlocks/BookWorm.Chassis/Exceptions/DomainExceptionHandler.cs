using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BookWorm.Chassis.Exceptions;

public abstract class DomainException(string message) : Exception(message);

internal sealed class DomainExceptionHandler(ILogger<DomainExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        if (exception is not DomainException domainException)
        {
            return false;
        }

        logger.LogWarning(
            exception,
            "[{Handler}] Domain rule violation: {Message}",
            nameof(DomainExceptionHandler),
            domainException.Message
        );

        await TypedResults
            .Problem(
                title: "A domain rule violation occurred.",
                detail: domainException.Message,
                statusCode: StatusCodes.Status422UnprocessableEntity
            )
            .ExecuteAsync(httpContext);

        return true;
    }
}

public static class DomainExceptionHandlerExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the <see cref="DomainExceptionHandler" /> in the ASP.NET Core exception handling pipeline.
        /// </summary>
        public void AddDomainExceptionHandler()
        {
            services.AddExceptionHandler<DomainExceptionHandler>();
        }
    }
}
