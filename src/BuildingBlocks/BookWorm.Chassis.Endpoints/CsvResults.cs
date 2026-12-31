using System.Globalization;
using System.Net.Mime;
using CsvHelper;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace BookWorm.Chassis.Endpoints;

public static class CsvResults
{
    public const string ContentType = $"{MediaTypeNames.Text.Csv}; charset=utf-8";
    public const int DefaultMaxExportRows = 50_000;

    /// <summary>
    ///     Creates an <see cref="IResult" /> that streams <paramref name="records" /> as an RFC 4180 CSV download
    ///     with UTF-8 BOM, invariant-culture formatting, and formula-injection escaping enabled.
    /// </summary>
    /// <typeparam name="T">The record type to serialize as CSV rows.</typeparam>
    /// <param name="records">The asynchronous sequence of records to write.</param>
    /// <param name="fileName">The download file name for the <c>Content-Disposition</c> header.</param>
    /// <param name="cancellationToken">A token to cancel streaming.</param>
    /// <returns>A streaming CSV <see cref="IResult" />.</returns>
    public static CsvStreamResult<T> Stream<T>(
        IAsyncEnumerable<T> records,
        string fileName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        return new(records, fileName, cancellationToken);
    }
}

public sealed class CsvStreamResult<T> : IResult
{
    private readonly CancellationToken _cancellationToken;

    internal CsvStreamResult(
        IAsyncEnumerable<T> records,
        string fileName,
        CancellationToken cancellationToken
    )
    {
        Records = records;
        FileName = fileName;
        _cancellationToken = cancellationToken;
    }

    private IAsyncEnumerable<T> Records { get; }

    private string FileName { get; }

    public async Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
            httpContext.RequestAborted,
            _cancellationToken
        );
        var ct = linkedCts.Token;

        // Advance once before setting CSV headers or writing the BOM so stream pipeline
        // behaviors (e.g. validation) can throw before the HTTP response starts.
        await using var enumerator = Records.GetAsyncEnumerator(ct);
        var hasFirst = await enumerator.MoveNextAsync();

        httpContext.Response.Headers.CacheControl = CacheControlHeaderValue.NoStoreString;
        httpContext.Response.Headers.XContentTypeOptions = "nosniff";

        var streamResult = TypedResults.Stream(
            async stream =>
            {
                var options = new CsvWriterOptions
                {
                    FormatProvider = CultureInfo.InvariantCulture,
                    Injection = CsvInjection.Escape,
                    WriteByteOrderMark = true,
                };

                await using var writer = CsvWriter.Create(stream, options, leaveOpen: true);
                await writer.WriteRecordsAsync(
                    hasFirst ? PrependFirstAsync(enumerator.Current, enumerator) : EmptyAsync(),
                    ct
                );
            },
            contentType: CsvResults.ContentType,
            fileDownloadName: FileName
        );

        await streamResult.ExecuteAsync(httpContext);
    }

    private static async IAsyncEnumerable<T> PrependFirstAsync(
        T first,
        IAsyncEnumerator<T> enumerator
    )
    {
        yield return first;

        while (await enumerator.MoveNextAsync())
        {
            yield return enumerator.Current;
        }
    }

    private static async IAsyncEnumerable<T> EmptyAsync()
    {
        await Task.CompletedTask;
        yield break;
    }
}
