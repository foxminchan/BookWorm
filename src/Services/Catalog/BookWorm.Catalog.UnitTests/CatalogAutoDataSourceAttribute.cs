namespace BookWorm.Catalog.UnitTests;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
internal sealed class CatalogAutoDataSourceAttribute()
    : AutoMoqDataSourceAttribute(() => BookWormFixtureFactory.Create(new CatalogCustomization()));
