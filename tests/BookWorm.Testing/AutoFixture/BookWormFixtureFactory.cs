using AutoFixture;

namespace BookWorm.Testing.AutoFixture;

public static class BookWormFixtureFactory
{
    public static IFixture Create(params ICustomization[] customizations)
    {
        var fixture = new Fixture();
        fixture.Customize(new BookWormCustomization());

        foreach (var customization in customizations)
        {
            fixture.Customize(customization);
        }

        return fixture;
    }
}
