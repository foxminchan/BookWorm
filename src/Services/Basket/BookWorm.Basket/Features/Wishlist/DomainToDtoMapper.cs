namespace BookWorm.Basket.Features.Wishlist;

internal static class DomainToDtoMapper
{
    extension(CustomerWishlist? model)
    {
        public WishlistDto ToWishlistDto()
        {
            return model is null
                ? new([])
                : new([
                    .. model
                        .Items.OrderByDescending(i => i.AddedAt)
                        .Select(i => new WishlistItemDto(i.Id.Value.ToString("D"), i.AddedAt)),
                ]);
        }
    }
}
