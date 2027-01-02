using AutoFixture;
using AutoFixture.AutoMoq;

namespace BookWorm.Testing.AutoFixture;

public sealed class BookWormCustomization : ICustomization
{
    public void Customize(IFixture fixture)
    {
        fixture.Customize(new AutoMoqCustomization { ConfigureMembers = false });

        foreach (var throwing in fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList())
        {
            fixture.Behaviors.Remove(throwing);
        }

        fixture.Behaviors.Add(new OmitOnRecursionBehavior());
        fixture.Customizations.Add(new GuidV7SpecimenBuilder());
        fixture.Customizations.Add(new VogenSpecimenBuilder());
    }
}
