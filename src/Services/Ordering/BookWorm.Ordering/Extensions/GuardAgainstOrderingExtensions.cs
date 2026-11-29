using BookWorm.Catalog.Grpc.Services;
using BookWorm.Chassis.Utilities.Guards;

namespace BookWorm.Ordering.Extensions;

internal static class GuardAgainstOrderingExtensions
{
    extension(Guard guard)
    {
        /// <summary>
        ///     Validates that the basket contains at least one item before creating an order.
        /// </summary>
        /// <param name="items">The basket items to validate.</param>
        /// <exception cref="OrderingDomainException">Thrown when the basket is empty.</exception>
        public void EmptyBasket(IReadOnlyCollection<Item> items)
        {
            if (items.Count == 0)
            {
                throw new OrderingDomainException("Cannot create an order from an empty basket.");
            }
        }

        /// <summary>
        ///     Validates that the book is not out of stock before adding it to an order.
        /// </summary>
        /// <param name="book">The catalog book response to validate.</param>
        /// <exception cref="OrderingDomainException">Thrown when the book is out of stock.</exception>
        public void OutOfStock(GetBookResponse book)
        {
            if (book.Status == BookStatus.OutOfStock)
            {
                throw new OrderingDomainException($"Book '{book.Id}' is out of stock.");
            }
        }
    }
}
