namespace BookWorm.Notification.Domain.Models;

internal sealed record BackInStockAlert(string FullName, string BookName, int StockQuantity);
