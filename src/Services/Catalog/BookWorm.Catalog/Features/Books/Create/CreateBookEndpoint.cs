using BookWorm.Catalog.Features.Books.Get;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Catalog.Features.Books.Create;

internal sealed class CreateBookEndpoint
    : IEndpoint<Created<BookId>, CreateBookCommand, ISender, LinkGenerator>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                BookConstants.Route,
                async (
                    [FromForm] CreateBookCommand command,
                    ISender sender,
                    LinkGenerator linker,
                    CancellationToken cancellationToken
                ) => await HandleAsync(command, sender, linker, cancellationToken)
            )
            .Accepts<CreateBookCommand>(MediaTypeNames.Multipart.FormData)
            .ProducesPost<BookId>()
            .WithTags(BookConstants.Tag)
            .WithName(nameof(CreateBookEndpoint))
            .WithSummary("Create Book")
            .WithDescription("Create a new book in the catalog using multipart form data")
            .WithFormOptions(true)
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public async Task<Created<BookId>> HandleAsync(
        CreateBookCommand command,
        ISender sender,
        LinkGenerator linker,
        CancellationToken cancellationToken = default
    )
    {
        var result = await sender.Send(command, cancellationToken);

        var path = linker.GetPathByName(nameof(GetBookEndpoint), new { id = result });

        return TypedResults.Created(path, result);
    }
}
