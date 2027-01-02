namespace BookWorm.Rating.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class RatingAutoDataSourceAttribute()
    : AutoMoqDataSourceAttribute(() => BookWormFixtureFactory.Create(new RatingCustomization()));
