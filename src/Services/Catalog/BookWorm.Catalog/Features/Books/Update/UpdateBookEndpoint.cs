using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Catalog.Features.Books.Update;

internal sealed class UpdateBookEndpoint : IEndpoint<NoContent, UpdateBookCommand, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(
                BookConstants.Route,
                async (
                    [FromForm] UpdateBookCommand command,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, cancellationToken)
            )
            .Accepts<UpdateBookCommand>(MediaTypeNames.Multipart.FormData)
            .ProducesPut()
            .WithETag()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(UpdateBookEndpoint))
            .WithSummary("Update Book")
            .WithDescription("Update a book if it exists")
            .WithFormOptions(true)
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        UpdateBookCommand command,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
