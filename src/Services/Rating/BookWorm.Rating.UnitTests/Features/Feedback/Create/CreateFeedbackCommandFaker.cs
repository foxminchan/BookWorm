using BookWorm.Rating.Features.Feedback.Create;

namespace BookWorm.Rating.UnitTests.Features.Feedback.Create;

internal sealed class CreateFeedbackCommandFaker : Faker<CreateFeedbackCommand>
{
    public CreateFeedbackCommandFaker()
    {
        CustomInstantiator(f =>
            new(
                Guid.CreateVersion7(),
                f.Name.FirstName(),
                f.Name.LastName(),
                f.Lorem.Sentence(),
                f.Random.Int(1, 5)
            )
        );
    }

    public CreateFeedbackCommand Generate()
    {
        return Generate(1)[0];
    }
}
