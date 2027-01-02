namespace BookWorm.Ordering.WebHooks.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class WebHooksAutoArgumentsAttribute(params object?[] values)
    : AutoMoqArgumentsAttribute(
        () => BookWormFixtureFactory.Create(new WebHooksCustomization()),
        values
    );
