using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.SharedKernel.SeedWork;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class EntityTests : ArchUnitBaseTest
{
    [Test]
    public void GivenEntities_WhenCheckingDomainEvents_ThenShouldInheritFromHasDomainEventsBase()
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(Entity))
            .And()
            .DoNotHaveName(nameof(Entity))
            .And()
            .AreNotAbstract()
            .Should()
            .BeAssignableTo(typeof(HasDomainEvents))
            .Because("Entities should be able to raise domain events through HasDomainEventsBase.")
            .Check(Architecture);
    }

    [Test]
    public void GivenEntities_WhenCheckingMethods_ThenShouldNotExposeCollections()
    {
        MethodMembers()
            .That()
            .AreDeclaredIn(Classes().That().AreAssignableTo(typeof(Entity)))
            .And()
            .ArePublic()
            .Should()
            .NotHaveReturnType(typeof(List<>))
            .AndShould()
            .NotHaveReturnType(typeof(HashSet<>))
            .Because(
                "Entities should not expose mutable collections directly; use IReadOnlyCollection instead."
            )
            .Check(Architecture);
    }
}
