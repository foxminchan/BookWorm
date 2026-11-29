using BookWorm.Catalog.Features.Books.Get;
using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Catalog.Features.Books.Create;

public sealed class CreateBookRequest
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IFormFile? Image { get; init; }
    public decimal Price { get; init; }
    public decimal? PriceSale { get; init; }
    public Guid CategoryId { get; init; }
    public Guid PublisherId { get; init; }
    public Guid[] AuthorIds { get; init; } = [];
}

internal sealed class CreateBookEndpoint
    : IEndpoint<Created<BookId>, CreateBookRequest, ISender, LinkGenerator>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(
                "/books",
                async (
                    [FromForm] CreateBookRequest request,
                    ISender sender,
                    LinkGenerator linker
                ) => await HandleAsync(request, sender, linker)
            )
            .Accepts<CreateBookRequest>(MediaTypeNames.Multipart.FormData)
            .ProducesPost<BookId>()
            .WithTags(nameof(Book))
            .WithName(nameof(CreateBookEndpoint))
            .WithSummary("Create Book")
            .WithDescription("Create a book")
            .WithFormOptions(true)
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUserWrite)
            .RequirePerUserRateLimit();
    }

    public async Task<Created<BookId>> HandleAsync(
        CreateBookRequest request,
        ISender sender,
        LinkGenerator linker,
        CancellationToken cancellationToken = default
    )
    {
        var command = new CreateBookCommand
        {
            Name = request.Name,
            Description = request.Description,
            Image = request.Image,
            Price = request.Price,
            PriceSale = request.PriceSale,
            CategoryId = request.CategoryId,
            PublisherId = request.PublisherId,
            AuthorIds = request.AuthorIds,
        };

        var result = await sender.Send(command, cancellationToken);

        var path = linker.GetPathByName(nameof(GetBookEndpoint), new { id = result });

        return TypedResults.Created(path, result);
    }
}
