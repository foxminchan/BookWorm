namespace BookWorm.Catalog.Features.Books.Export;

internal sealed class ExportBooksEndpoint
    : IEndpoint<CsvStreamResult<BookExportRow>, ExportBooksQuery, ISender>
{
    private const string FileName = "catalog.csv";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(
                BookConstants.ExportRoute,
                async (
                    [AsParameters] ExportBooksQuery query,
                    ISender sender,
                    CancellationToken cancellationToken
                ) => await HandleAsync(query, sender, cancellationToken)
            )
            .ProducesStream(CsvResults.ContentType)
            .WithTags(BookConstants.Tag)
            .WithName(nameof(ExportBooksEndpoint))
            .WithSummary("Export Books")
            .WithDescription("Stream filtered catalog books as a downloadable CSV report")
            .MapToApiVersion(ApiVersions.V1)
            .RequireAuthorization(Authorization.Policies.BusinessUser)
            .RequirePerUserRateLimit();
    }

    public Task<CsvStreamResult<BookExportRow>> HandleAsync(
        ExportBooksQuery query,
        ISender sender,
        CancellationToken cancellationToken = default
    )
    {
        var stream = sender.CreateStream(query, cancellationToken);
        return Task.FromResult(CsvResults.Stream(stream, FileName, cancellationToken));
    }
}
