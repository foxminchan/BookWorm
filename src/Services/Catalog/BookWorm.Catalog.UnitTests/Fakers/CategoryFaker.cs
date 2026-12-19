using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Constants.Other;

namespace BookWorm.Catalog.UnitTests.Fakers;

internal sealed class CategoryFaker : Faker<Category>
{
    public CategoryFaker()
    {
        Randomizer.Seed = new(Seeder.DefaultSeed);
        CustomInstantiator(f => new(f.Commerce.Categories(1)[0]))
            .RuleFor(c => c.Id, _ => CategoryId.From(Guid.CreateVersion7()));
    }

    public Category[] Generate()
    {
        return [.. Generate(Seeder.DefaultCount)];
    }
}
