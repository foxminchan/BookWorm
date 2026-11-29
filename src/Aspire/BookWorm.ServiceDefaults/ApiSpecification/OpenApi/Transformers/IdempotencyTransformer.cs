using Microsoft.AspNetCore.OpenApi;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;

namespace BookWorm.ServiceDefaults.ApiSpecification.OpenApi.Transformers;

public sealed record IdempotencyMetadata(string? Description = null);

public sealed class IdempotencyTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        operation.Parameters ??= [];

        if (
            operation.Parameters.Any(p =>
                p.In == ParameterLocation.Header
                && string.Equals(p.Name, HeaderNames.RequestId, StringComparison.OrdinalIgnoreCase)
            )
        )
        {
            return Task.CompletedTask;
        }

        var description = context
            .Description.ActionDescriptor.EndpointMetadata.OfType<IdempotencyMetadata>()
            .FirstOrDefault()
            ?.Description;

        operation.Parameters.Add(
            new OpenApiParameter
            {
                Name = HeaderNames.RequestId,
                In = ParameterLocation.Header,
                Required = true,
                Description = description ?? "The idempotency key for the request",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            }
        );

        return Task.CompletedTask;
    }
}
