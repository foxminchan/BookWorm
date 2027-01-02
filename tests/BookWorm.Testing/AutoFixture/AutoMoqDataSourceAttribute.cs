using AutoFixture;
using AutoFixture.TUnit;

namespace BookWorm.Testing.AutoFixture;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class AutoMoqDataSourceAttribute : AutoDataSourceAttribute
{
    public AutoMoqDataSourceAttribute()
        : base(() => BookWormFixtureFactory.Create()) { }

    protected AutoMoqDataSourceAttribute(Func<IFixture> fixtureFactory)
        : base(fixtureFactory) { }
}
