using BookWorm.Rating.Domain.ValueObjects;
using BookWorm.Rating.Features.Feedback.Create;
using FeedbackEntity = BookWorm.Rating.Domain.AggregatesModel.FeedbackAggregate.Feedback;

namespace BookWorm.Rating.UnitTests;

internal sealed class RatingCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture.Register(() =>
            new FeedbackEntity(
                BookId.From(Guid.CreateVersion7()),
                $"First{Guid.CreateVersion7():N}"[..16],
                $"Last{Guid.CreateVersion7():N}"[..16],
                $"Comment {Guid.CreateVersion7():N}",
                Random.Shared.Next(0, 6),
                UserId.From(Guid.CreateVersion7())
            )
        );

        fixture.Register(() =>
            new CreateFeedbackCommand(
                Guid.CreateVersion7(),
                $"First{Guid.CreateVersion7():N}"[..16],
                $"Last{Guid.CreateVersion7():N}"[..16],
                $"Comment {Guid.CreateVersion7():N}",
                Random.Shared.Next(1, 6)
            )
        );
    }
}
