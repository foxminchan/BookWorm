using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Ordering.Extensions;

internal static class BuyerIdExtensions
{
    extension(string? userId)
    {
        public BuyerId ToBuyerId()
        {
            userId = Guard.Against.NotAuthenticated(userId);
            var buyerId = Guard.Against.InvalidGuid(userId, "Invalid Buyer ID format.");

            return BuyerId.From(buyerId);
        }
    }
}
