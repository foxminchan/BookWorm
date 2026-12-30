using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.OpenApi;

namespace BookWorm.Chassis.Endpoints.OpenApi.Transformers;

internal sealed class AuthorizationChecksTransformer(IConfiguration configuration)
    : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        var scopes = configuration["AzureAd:Scopes"]
            ?.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (scopes is not { Length: > 0 })
        {
            return Task.CompletedTask;
        }

        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (
            metadata.OfType<IAllowAnonymous>().Any()
            || (
                !metadata.OfType<IAuthorizeData>().Any()
                && !metadata.OfType<AuthorizationPolicy>().Any()
                && !metadata.OfType<IAuthorizationRequirementData>().Any()
            )
        )
        {
            return Task.CompletedTask;
        }

        operation.Responses ??= [];
        operation.Responses.TryAdd(
            $"{StatusCodes.Status401Unauthorized}",
            new OpenApiResponse { Description = "Unauthorized" }
        );
        operation.Responses.TryAdd(
            $"{StatusCodes.Status403Forbidden}",
            new OpenApiResponse { Description = "Forbidden" }
        );

        var oAuthScheme = new OpenApiSecuritySchemeReference(OAuthDefaults.DisplayName);

        operation.Security = [new() { [oAuthScheme] = [.. scopes] }];

        return Task.CompletedTask;
    }
}
