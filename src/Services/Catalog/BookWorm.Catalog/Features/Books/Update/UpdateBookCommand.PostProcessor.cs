namespace BookWorm.Catalog.Features.Books.Update;

internal sealed class UpdateBookPostProcessor(IBlobService blobService)
    : MessagePostProcessor<UpdateBookCommand, Unit>
{
    protected override ValueTask Handle(
        UpdateBookCommand request,
        Unit response,
        CancellationToken cancellationToken
    )
    {
        return request.OldImageUrn is not null
            ? new(blobService.DeleteFileAsync(request.OldImageUrn, cancellationToken))
            : ValueTask.CompletedTask;
    }
}
