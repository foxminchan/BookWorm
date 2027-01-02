namespace BookWorm.Basket.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class BasketAutoDataSourceAttribute()
    : AutoMoqDataSourceAttribute(() => BookWormFixtureFactory.Create(new BasketCustomization()));
