using AutoFixture.Kernel;

namespace BookWorm.Testing.AutoFixture;

public sealed class GuidV7SpecimenBuilder : ISpecimenBuilder
{
    public object Create(object request, ISpecimenContext context)
    {
        return request is Type type && type == typeof(Guid)
            ? Guid.CreateVersion7()
            : NoSpecimen.Instance;
    }
}
