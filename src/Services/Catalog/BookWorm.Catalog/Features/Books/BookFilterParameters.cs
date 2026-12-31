namespace BookWorm.Catalog.Features.Books;

internal abstract record BookFilterParameters(
    [property: Description("Property to order results by")]
    [property: DefaultValue(nameof(Book.Name))]
        string? OrderBy = nameof(Book.Name),
    [property: Description("Whether to order results in descending order")]
    [property: DefaultValue(false)]
        bool IsDescending = false,
    [property: Description("Search term to filter results by")]
    [property: DefaultValue(null)]
        string? Search = null,
    [property: Description("Minimum price to filter results by")]
    [property: DefaultValue(null)]
        decimal? MinPrice = null,
    [property: Description("Maximum price to filter results by")]
    [property: DefaultValue(null)]
        decimal? MaxPrice = null,
    [property: Description("Category IDs to filter results by")]
    [property: DefaultValue(null)]
        Guid[]? CategoryId = null,
    [property: Description("Publisher IDs to filter results by")]
    [property: DefaultValue(null)]
        Guid[]? PublisherId = null,
    [property: Description("Author IDs to filter results by")]
    [property: DefaultValue(null)]
        Guid[]? AuthorIds = null
);
