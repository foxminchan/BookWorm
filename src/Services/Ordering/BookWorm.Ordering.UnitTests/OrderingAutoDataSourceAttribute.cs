namespace BookWorm.Ordering.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class OrderingAutoDataSourceAttribute()
    : AutoMoqDataSourceAttribute(() => BookWormFixtureFactory.Create(new OrderingCustomization()));
