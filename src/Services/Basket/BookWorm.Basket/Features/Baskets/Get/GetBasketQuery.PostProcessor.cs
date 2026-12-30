namespace BookWorm.Basket.Features.Baskets.Get;

internal sealed class GetBasketPostProcessor(IBookService bookService)
    : IPipelineBehavior<GetBasketQuery, CustomerBasketDto>
{
    public async ValueTask<CustomerBasketDto> Handle(
        GetBasketQuery message,
        MessageHandlerDelegate<GetBasketQuery, CustomerBasketDto> next,
        CancellationToken cancellationToken
    )
    {
        var response = await next(message, cancellationToken);

        if (response.Items.Count == 0)
        {
            return response;
        }

        var bookIds = response.Items.Select(item => item.Id!).Distinct().ToList();

        var bookResponses = await bookService.GetBooksByIdsAsync(bookIds, cancellationToken);

        if (bookResponses?.Books.Count is null or 0)
        {
            return response;
        }

        var bookLookup = bookResponses.Books.ToDictionary(
            b => b.Id,
            StringComparer.OrdinalIgnoreCase
        );
        List<BasketItemDto> enrichedItems = [with(response.Items.Count)];

        foreach (var item in response.Items)
        {
            if (!bookLookup.TryGetValue(item.Id!, out var bookResponse))
            {
                enrichedItems.Add(item);
                continue;
            }

            enrichedItems.Add(
                item with
                {
                    Name = bookResponse.Name,
                    PriceSale = bookResponse.PriceSale,
                    Price = (decimal)bookResponse.Price!,
                }
            );
        }

        return response with
        {
            Items = enrichedItems,
        };
    }
}
