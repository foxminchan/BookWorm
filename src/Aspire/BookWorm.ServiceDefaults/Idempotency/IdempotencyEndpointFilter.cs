using BookWorm.ServiceDefaults.ApiSpecification.OpenApi;
using BookWorm.ServiceDefaults.ApiSpecification.OpenApi.Transformers;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace BookWorm.ServiceDefaults.Idempotency;

internal sealed class IdempotencyEndpointFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var httpContext = context.HttpContext;
        var request = httpContext.Request;

        if (IsIdempotentMethod(request))
        {
            return await next(context);
        }

        var requestId = ValidateRequest(request);

        if (httpContext.Response.StatusCode == StatusCodes.Status400BadRequest)
        {
            return await next(context);
        }

        var requestManager = httpContext.RequestServices.GetRequiredService<IRequestManager>();
        var clientRequest = CreateClientRequest(request, requestId);

        if (!await requestManager.TryCreateAsync(clientRequest, httpContext.RequestAborted))
        {
            return TypedResults.Conflict(
                new ProblemDetails { Detail = "You have already requested this operation." }
            );
        }

        try
        {
            var response = await next(context);

            if (IsServerError(request, response))
            {
                await requestManager.DeleteAsync(clientRequest.Id, CancellationToken.None);
            }

            return response;
        }
        catch
        {
            await requestManager.DeleteAsync(clientRequest.Id, CancellationToken.None);
            throw;
        }
    }

    private static string ValidateRequest(HttpRequest httpRequest)
    {
        var requestId = httpRequest.Headers[HeaderNames.RequestId].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(requestId))
        {
            return requestId;
        }

        var error = new ValidationFailure(
            HeaderNames.RequestId,
            $"{HeaderNames.RequestId} header is required for {HttpMethods.Post} and {HttpMethods.Patch} requests."
        );

        throw new ValidationException([error]);
    }

    private static ClientRequest CreateClientRequest(HttpRequest httpRequest, string requestId)
    {
        var operationName = $"{httpRequest.Method}:{httpRequest.Path}";
        var userId = httpRequest.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var idempotencyKey = string.IsNullOrWhiteSpace(userId)
            ? $"{operationName}:{requestId}"
            : $"{userId}:{operationName}:{requestId}";

        return new()
        {
            Id = idempotencyKey,
            Name = operationName,
            Time = DateTime.UtcNow,
        };
    }

    private static bool IsServerError(HttpRequest httpRequest, object? response)
    {
        return response
                is IStatusCodeHttpResult { StatusCode: >= StatusCodes.Status500InternalServerError }
            || httpRequest.HttpContext.Response.StatusCode
                >= StatusCodes.Status500InternalServerError;
    }

    private static bool IsIdempotentMethod(HttpRequest httpRequest)
    {
        var method = httpRequest.Method;
        return HttpMethods.IsGet(method)
            || HttpMethods.IsDelete(method)
            || HttpMethods.IsPut(method)
            || HttpMethods.IsHead(method)
            || HttpMethods.IsOptions(method);
    }
}

public static class IdempotencyExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        ///     Registers the Redis-backed <see cref="IRequestManager" /> for HTTP endpoint idempotency.
        /// </summary>
        public void AddHttpIdempotency()
        {
            services.AddScoped<IRequestManager, RequestManager>();
        }
    }

    extension<TBuilder>(TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>
        ///     Adds an <see cref="IdempotencyEndpointFilter" /> to the endpoint and
        ///     adds an <see cref="IdempotencyTransformer" /> to the OpenAPI specification.
        /// </summary>
        /// <param name="description">
        ///     Optional description for the idempotency key header in the OpenAPI specification.
        /// </param>
        /// <returns>The endpoint convention builder for chaining.</returns>
        public TBuilder WithIdempotency(string? description = null)
        {
            if (description is not null)
            {
                builder.WithMetadata(new IdempotencyMetadata(description));
            }

            builder.AddEndpointFilter(new IdempotencyEndpointFilter());
            builder.AddOpenApiOperationTransformer<IdempotencyTransformer>();
            return builder;
        }
    }
}
