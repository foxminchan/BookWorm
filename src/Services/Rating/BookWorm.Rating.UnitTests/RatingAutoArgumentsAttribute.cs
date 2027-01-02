namespace BookWorm.Rating.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class RatingAutoArgumentsAttribute(params object?[] values)
    : AutoMoqArgumentsAttribute(
        () => BookWormFixtureFactory.Create(new RatingCustomization()),
        values
    );
