namespace BookWorm.Ordering.WebHooks.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class WebHooksAutoDataSourceAttribute()
    : AutoMoqDataSourceAttribute(() => BookWormFixtureFactory.Create(new WebHooksCustomization()));
