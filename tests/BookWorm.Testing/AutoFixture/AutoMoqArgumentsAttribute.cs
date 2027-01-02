using AutoFixture;
using AutoFixture.TUnit;

namespace BookWorm.Testing.AutoFixture;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class AutoMoqArgumentsAttribute : AutoArgumentsAttribute
{
    public AutoMoqArgumentsAttribute(params object?[] values)
        : base(() => BookWormFixtureFactory.Create(), values) { }

    protected AutoMoqArgumentsAttribute(Func<IFixture> fixtureFactory, params object?[] values)
        : base(fixtureFactory, values) { }
}
