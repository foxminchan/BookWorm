using Microsoft.AspNetCore.Mvc;

namespace BookWorm.Catalog.Features.Books.Update;

public sealed class UpdateBookRequest : IHasExpectedVersion
{
    public Guid Id { get; init; }
    public bool IsRemoveImage { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IFormFile? Image { get; init; }
    public decimal Price { get; init; }
    public decimal? PriceSale { get; init; }
    public Guid CategoryId { get; init; }
    public Guid PublisherId { get; init; }
    public Guid[] AuthorIds { get; init; } = [];

    uint? IHasExpectedVersion.ExpectedVersion { get; set; }
}

internal sealed class UpdateBookEndpoint : IEndpoint<NoContent, UpdateBookRequest, ISender>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/books", async ([FromForm] UpdateBookRequest request, ISender sender) =>
                await HandleAsync(request, sender)
            )
            .Accepts<UpdateBookRequest>(MediaTypeNames.Multipart.FormData)
            .ProducesPut()
            .WithETag()
            .WithTags(nameof(Book))
            .WithName(nameof(UpdateBookEndpoint))
            .WithSummary("Update Book")
            .WithDescription("Update a book if it exists")
            .WithFormOptions(true)
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUserWrite)
            .RequirePerUserRateLimit();
    }

    public async Task<NoContent> HandleAsync(
        UpdateBookRequest request,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var command = new UpdateBookCommand
        {
            Id = request.Id,
            IsRemoveImage = request.IsRemoveImage,
            Name = request.Name,
            Description = request.Description,
            Image = request.Image,
            Price = request.Price,
            PriceSale = request.PriceSale,
            CategoryId = request.CategoryId,
            PublisherId = request.PublisherId,
            AuthorIds = request.AuthorIds,
            ExpectedVersion = ((IHasExpectedVersion)request).ExpectedVersion,
        };

        await sender.Send(command, cancellationToken);

        return TypedResults.NoContent();
    }
}
