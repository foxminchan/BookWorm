namespace BookWorm.Basket.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class BasketAutoArgumentsAttribute(params object?[] values)
    : AutoMoqArgumentsAttribute(
        () => BookWormFixtureFactory.Create(new BasketCustomization()),
        values
    );
