using BookWorm.Notification.Domain.Attributes;

namespace BookWorm.Notification.Domain.Models;

internal sealed record PriceDropAlert(
    string FullName,
    string BookName,
    [property: Format("C")] decimal PreviousPrice,
    [property: Format("C")] decimal NewPrice
);
