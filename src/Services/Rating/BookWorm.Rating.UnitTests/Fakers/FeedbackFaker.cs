using BookWorm.Constants.Other;
using BookWorm.Rating.Domain.FeedbackAggregator;

namespace BookWorm.Rating.UnitTests.Fakers;

internal sealed class FeedbackFaker : Faker<Feedback>
{
    public FeedbackFaker()
    {
        Randomizer.Seed = new(Seeder.DefaultSeed);
        CustomInstantiator(f =>
            new(
                BookId.From(f.Random.Guid()),
                f.Name.FirstName(),
                f.Name.LastName(),
                f.Lorem.Sentence(),
                f.Random.Int(0, 5),
                UserId.From(f.Random.Guid())
            )
        );
    }

    public Feedback[] Generate()
    {
        return [.. Generate(Seeder.DefaultCount)];
    }
}
