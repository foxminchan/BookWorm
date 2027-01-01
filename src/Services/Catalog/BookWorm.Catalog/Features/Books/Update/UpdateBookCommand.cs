using BookWorm.Catalog.Features.Books.StockAlerts;
using BookWorm.Chassis.CQRS;
using BookWorm.Chassis.Utilities.Guards;
using BookWorm.Contracts;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace BookWorm.Catalog.Features.Books.Update;

[Transactional]
internal sealed class UpdateBookCommand : ICommand, IHasExpectedVersion, IBookInput
{
    public Guid Id { get; init; }
    public bool IsRemoveImage { get; init; }

    [JsonIgnore]
    public string? ImageUrn { get; set; }

    [JsonIgnore]
    public string? OldImageUrn { get; set; }

    public int? StockQuantity { get; init; }

    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public IFormFile? Image { get; init; }
    public decimal Price { get; init; }
    public decimal? PriceSale { get; init; }
    public Guid CategoryId { get; init; }
    public Guid PublisherId { get; init; }
    public Guid[] AuthorIds { get; init; } = [];

    [JsonIgnore]
    public uint? ExpectedVersion { get; set; }
}

internal sealed class UpdateBookHandler(
    IBookRepository repository,
    IBlobService? blobService = null,
    IMessageBus? messageBus = null,
    IStockAlertRepository? stockAlertRepository = null,
    TimeProvider? timeProvider = null,
    ILogger<UpdateBookHandler>? logger = null,
    IDbContextOutbox? outbox = null
) : ICommandHandler<UpdateBookCommand>
{
    public async ValueTask<Unit> Handle(
        UpdateBookCommand request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var book = await repository.GetByIdForUpdateAsync(request.Id, true, cancellationToken);

            Guard.Against.NotFound(book, request.Id);

            EnsureExpectedVersion(book, request);

            var previousImage = book.Image;
            var imageName = request.IsRemoveImage ? null : request.ImageUrn ?? previousImage;
            var previousEffectivePrice = book.Price.DiscountPrice ?? book.Price.OriginalPrice;
            var previousStatus = book.Status;

            book.Update(
                request.Name,
                request.Description,
                request.Price,
                request.PriceSale,
                imageName,
                CategoryId.From(request.CategoryId),
                PublisherId.From(request.PublisherId),
                [.. request.AuthorIds.Select(AuthorId.From)]
            );

            if (request.StockQuantity is { } stockQuantity)
            {
                book.SetStockQuantity(stockQuantity);
            }

            await PersistAndPublishAsync(
                book,
                previousEffectivePrice,
                previousStatus,
                cancellationToken
            );

            SetOldImageUrnIfReplaced(request, previousImage);

            return Unit.Value;
        }
        catch
        {
            await CleanupOrphanedImageAsync(request);
            throw;
        }
    }

    private static void EnsureExpectedVersion(Book book, UpdateBookCommand request)
    {
        if (request.ExpectedVersion is { } expectedVersion && book.RowVersion != expectedVersion)
        {
            throw new DbUpdateConcurrencyException(
                $"Book '{request.Id}' was modified by another request "
                    + $"(expected version {expectedVersion}, actual {book.RowVersion})."
            );
        }
    }

    private async Task PersistAndPublishAsync(
        Book book,
        decimal previousEffectivePrice,
        Status previousStatus,
        CancellationToken cancellationToken
    )
    {
        var dbContext = outbox is not null ? repository.UnitOfWork as CatalogDbContext : null;
        var useOutbox = outbox is not null && dbContext is not null;
        var publisher = useOutbox ? outbox : messageBus;

        if (useOutbox)
        {
            outbox!.Enroll(dbContext!);
        }

        var newEffectivePrice = book.Price.DiscountPrice ?? book.Price.OriginalPrice;
        if (newEffectivePrice < previousEffectivePrice && publisher is not null)
        {
            await publisher.PublishAsync(
                new BookPriceChangedIntegrationEvent(
                    (Guid)book.Id,
                    book.Name!,
                    previousEffectivePrice,
                    newEffectivePrice
                )
            );
        }

        if (previousStatus == Status.OutOfStock && book.Status == Status.InStock)
        {
            await StockAlertPublisher.PublishRestockedAsync(
                book,
                stockAlertRepository,
                publisher,
                timeProvider,
                cancellationToken
            );
        }

        if (useOutbox)
        {
            await outbox!.SaveChangesAndFlushMessagesAsync(cancellationToken);
        }
        else
        {
            await repository.UnitOfWork.SaveEntitiesAsync(cancellationToken);
        }
    }

    private async Task CleanupOrphanedImageAsync(UpdateBookCommand request)
    {
        if (request.ImageUrn is null || blobService is null)
        {
            return;
        }

        try
        {
            await blobService.DeleteFileAsync(request.ImageUrn, CancellationToken.None);
        }
        catch (Exception cleanupEx)
        {
            logger?.LogError(
                cleanupEx,
                "Failed to delete orphaned book image {ImageUrn} for book {BookId} after update failure",
                request.ImageUrn,
                request.Id
            );
        }
    }

    private static void SetOldImageUrnIfReplaced(UpdateBookCommand request, string? previousImage)
    {
        if (previousImage is null)
        {
            return;
        }

        var isReplaced =
            request.ImageUrn is not null
            && !string.Equals(previousImage, request.ImageUrn, StringComparison.Ordinal);

        if (request.IsRemoveImage || isReplaced)
        {
            request.OldImageUrn = previousImage;
        }
    }
}
