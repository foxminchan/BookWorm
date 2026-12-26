namespace BookWorm.Basket.Configurations;

public sealed class AbandonedBasketOptions
{
    public const string SectionName = "AbandonedBasket";
    public TimeSpan AbandonmentThreshold { get; init; } = TimeSpan.FromHours(24);
}
