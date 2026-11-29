namespace BookWorm.Catalog.Features.Books.Update;

internal sealed class UpdateBookPreProcessor(IBlobService blobService)
    : MessagePreProcessor<UpdateBookCommand, Unit>
{
    protected override async ValueTask Handle(
        UpdateBookCommand request,
        CancellationToken cancellationToken
    )
    {
        if (!request.IsRemoveImage && request.Image is not null)
        {
            var urn = await blobService.UploadFileAsync(request.Image, cancellationToken);
            request.ImageUrn = urn;
        }
    }
}
