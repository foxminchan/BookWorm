namespace BookWorm.Catalog.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class CatalogAutoArgumentsAttribute(params object?[] values)
    : AutoMoqArgumentsAttribute(
        () => BookWormFixtureFactory.Create(new CatalogCustomization()),
        values
    );
