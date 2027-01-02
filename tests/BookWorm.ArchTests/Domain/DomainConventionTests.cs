using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.Chassis.Data.Repository;
using BookWorm.Chassis.Exceptions;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class DomainConventionTests : ArchUnitBaseTest
{
    [Test]
    public void GivenRepositoryInterfaces_WhenCheckingNamingConventions_ThenShouldFollowPattern()
    {
        Interfaces()
            .That()
            .HaveNameEndingWith("Repository")
            .Should()
            .HaveNameStartingWith("I")
            .Because("Repository interfaces should follow naming conventions with 'I' prefix.")
            .Check(Architecture);
    }

    [Test]
    public void GivenDomainServices_WhenCheckingStructure_ThenShouldBeSealed()
    {
        Classes()
            .That()
            .HaveNameEndingWith("Service")
            .And()
            .ResideInNamespaceMatching($"{nameof(BookWorm)}")
            .Should()
            .BePublic()
            .OrShould()
            .BeInternal()
            .AndShould()
            .BeSealed()
            .Because(
                "Domain services should be public and sealed to provide specific domain operations."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenDomainExceptions_WhenCheckingConventions_ThenShouldFollowStandardRules()
    {
        Classes()
            .That()
            .HaveNameEndingWith(nameof(Exception))
            .And()
            .ResideInNamespaceMatching($"{nameof(BookWorm)}")
            .And()
            .DoNotResideInNamespaceMatching($"{nameof(BookWorm)}.Chassis.*")
            .And()
            .DoNotResideInNamespaceMatching($"{nameof(BookWorm)}.*.Infrastructure.*")
            .Should()
            .BeSealed()
            .AndShould()
            .BeAssignableTo(typeof(Exception))
            .Because("Domain exceptions should be sealed and derive from System.Exception.")
            .Check(Architecture);
    }

    [Test]
    public void GivenDomainExceptionNamedClasses_WhenCheckingInheritance_ThenShouldExtendDomainException()
    {
        Classes()
            .That()
            .HaveNameEndingWith(nameof(DomainException))
            .And()
            .DoNotHaveName(nameof(DomainException))
            .And()
            .ResideInNamespaceMatching($"{nameof(BookWorm)}")
            .Should()
            .BeAssignableTo(typeof(DomainException))
            .Because(
                "All *DomainException types must extend DomainException so DomainExceptionHandler maps them to HTTP 422 Problem Details."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenInfrastructureRepositories_WhenCheckingImplementation_ThenShouldImplementRepositoryInterface()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{nameof(BookWorm)}.*.Infrastructure")
            .And()
            .HaveNameEndingWith("Repository")
            .And()
            .DoNotHaveNameEndingWith("BasketRepository")
            .And()
            .DoNotHaveNameEndingWith("WishlistRepository")
            .Should()
            .ImplementInterface(typeof(IRepository<>))
            .OrShould()
            .ImplementInterface(typeof(IUnitOfWork))
            .Because(
                "Infrastructure repository implementations should implement domain repository interfaces."
            )
            .Check(Architecture);
    }
}
