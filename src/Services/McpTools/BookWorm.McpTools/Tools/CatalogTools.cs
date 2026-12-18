using System.Text.Json.Serialization.Metadata;
using Grpc.Core;

namespace BookWorm.McpTools.Tools;

[McpServerToolType]
public sealed class CatalogTools(IBookService bookService, ILogger<CatalogTools>? logger = null)
{
    private const int MaxBookResults = 20;
    private const int MaxMetadataResults = 50;

    [McpMeta("category", "catalog")]
    [McpServerTool(
        Name = "search_catalog",
        Title = "Search BookWorm Catalog",
        ReadOnly = true,
        Idempotent = true,
        Destructive = false,
        OpenWorld = false
    )]
    [Description("Searches the BookWorm catalog for a provided book description")]
    [return: Description("A JSON array of books matching the description or a not found message")]
    public Task<string> SearchCatalogAsync(
        [Description("The product description for which to search")]
        string description,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return Task.FromResult("Please provide a non-empty description to search the catalog.");
        }

        return ExecuteListCallAsync(
            ct => bookService.ListBooksAsync(description, ct),
            BookSerializationContext.Default.IReadOnlyListBook,
            "We couldn't find any books matching your description. Please try again with a different description.",
            "searching catalog",
            "There was an error while searching the catalog. Please try again later.",
            MaxBookResults,
            cancellationToken
        );
    }

    [McpMeta("category", "catalog")]
    [McpServerTool(
        Name = "get_book",
        Title = "Get Book Details",
        ReadOnly = true,
        Idempotent = true,
        Destructive = false,
        OpenWorld = false
    )]
    [Description("Retrieves full details for a specific book by its unique identifier")]
    [return: Description("A JSON object with the book details or a not found message")]
    public Task<string> GetBookAsync(
        [Description("The unique identifier of the book to retrieve")]
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        if (id == Guid.Empty)
        {
            return Task.FromResult("Please provide a valid non-empty book ID.");
        }

        var notFoundMessage = $"No book found with ID {id}.";

        return ExecuteCatalogCallAsync(
            async () =>
            {
                var book = await bookService.GetBookByIdAsync(id, cancellationToken);

                return book is null
                    ? notFoundMessage
                    : JsonSerializer.Serialize(book, BookSerializationContext.Default.Book);
            },
            $"retrieving book {id}",
            "There was an error retrieving the book. Please try again later.",
            cancellationToken,
            notFoundMessage
        );
    }

    [McpMeta("category", "catalog")]
    [McpServerTool(
        Name = "list_categories",
        Title = "List Book Categories",
        ReadOnly = true,
        Idempotent = true,
        Destructive = false,
        OpenWorld = false
    )]
    [Description("Retrieves all available book categories from the BookWorm catalog")]
    [return: Description("A JSON array of categories or a message when none are available")]
    public Task<string> ListCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return ExecuteListCallAsync(
            bookService.ListCategoriesAsync,
            BookSerializationContext.Default.IReadOnlyListCategory,
            "No categories are currently available.",
            "listing categories",
            "There was an error retrieving categories. Please try again later.",
            MaxMetadataResults,
            cancellationToken
        );
    }

    [McpMeta("category", "catalog")]
    [McpServerTool(
        Name = "list_authors",
        Title = "List Book Authors",
        ReadOnly = true,
        Idempotent = true,
        Destructive = false,
        OpenWorld = false
    )]
    [Description("Retrieves all authors available in the BookWorm catalog")]
    [return: Description("A JSON array of authors or a message when none are available")]
    public Task<string> ListAuthorsAsync(CancellationToken cancellationToken = default)
    {
        return ExecuteListCallAsync(
            bookService.ListAuthorsAsync,
            BookSerializationContext.Default.IReadOnlyListAuthor,
            "No authors are currently available.",
            "listing authors",
            "There was an error retrieving authors. Please try again later.",
            MaxMetadataResults,
            cancellationToken
        );
    }

    private Task<string> ExecuteListCallAsync<T>(
        Func<CancellationToken, Task<IReadOnlyList<T>>> fetchAsync,
        JsonTypeInfo<IReadOnlyList<T>> typeInfo,
        string emptyMessage,
        string operation,
        string errorMessage,
        int maxResults,
        CancellationToken cancellationToken
    )
    {
        return ExecuteCatalogCallAsync(
            async () =>
            {
                var items = await fetchAsync(cancellationToken);

                if (items.Count == 0)
                {
                    return emptyMessage;
                }

                if (items.Count > maxResults)
                {
                    items = [.. items.Take(maxResults)];
                }

                return JsonSerializer.Serialize(items, typeInfo);
            },
            operation,
            errorMessage,
            cancellationToken
        );
    }

    private async Task<string> ExecuteCatalogCallAsync(
        Func<Task<string>> action,
        string operation,
        string errorMessage,
        CancellationToken cancellationToken,
        string? notFoundMessage = null
    )
    {
        try
        {
            return await action();
        }
        catch (RpcException ex)
            when (ex.StatusCode == StatusCode.NotFound && notFoundMessage is not null)
        {
            return notFoundMessage;
        }
        catch (RpcException ex)
            when (ex.StatusCode == StatusCode.Cancelled || cancellationToken.IsCancellationRequested
                 )
        {
            throw;
        }
        catch (RpcException ex)
        {
            logger?.LogWarning(ex, "gRPC call failed while {Operation}", operation);
            return errorMessage;
        }
    }
}

[JsonSerializable(typeof(IReadOnlyList<Book>))]
[JsonSerializable(typeof(Book))]
[JsonSerializable(typeof(IReadOnlyList<Category>))]
[JsonSerializable(typeof(IReadOnlyList<Author>))]
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
)]
internal sealed partial class BookSerializationContext : JsonSerializerContext;
