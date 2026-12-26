using BookWorm.Notification.Domain.Attributes;

namespace BookWorm.Notification.Domain.Models;

internal sealed record AbandonedBasketReminder(
    string FullName,
    int ItemCount,
    int TotalQuantity,
    [property: Format("yyyy-MM-dd HH:mm 'UTC'")] DateTime LastActivityAtUtc
);
