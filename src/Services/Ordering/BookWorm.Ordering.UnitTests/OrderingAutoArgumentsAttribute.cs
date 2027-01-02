namespace BookWorm.Ordering.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class OrderingAutoArgumentsAttribute(params object?[] values)
    : AutoMoqArgumentsAttribute(
        () => BookWormFixtureFactory.Create(new OrderingCustomization()),
        values
    );
