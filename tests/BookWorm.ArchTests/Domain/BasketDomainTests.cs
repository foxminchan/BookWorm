using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.Basket.Domain.AggregatesModel.BasketAggregate;
using BookWorm.Basket.Domain.AggregatesModel.WishlistAggregate;
using BookWorm.SharedKernel.SeedWork;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class BasketDomainTests : ArchUnitBaseTest
{
    private const string DomainNamespace = $"{nameof(BookWorm)}.{nameof(Basket)}.{nameof(Domain)}";

    [Test]
    public void GivenBasketDomain_WhenCheckingClasses_ThenShouldBeSealed()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .And()
            .DoNotHaveNameStartingWith("__")
            .And()
            .AreNotNested()
            .Should()
            .BeSealed()
            .Because("Domain classes should be sealed to prevent subclassing.")
            .Check(Architecture);
    }

    [Test]
    public void GivenBasketDomain_WhenCheckingClasses_ThenShouldBePublic()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .And()
            .AreNotNested()
            .Should()
            .BePublic()
            .Because(
                "Classes in the domain layer should be public to allow access from other layers, such as application and infrastructure."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenBasketDomain_WhenCheckingClasses_ThenShouldNotBeAbstract()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .And()
            .DoNotHaveNameStartingWith("__")
            .And()
            .AreNotNested()
            .Should()
            .NotBeAbstract()
            .Check(Architecture);
    }

    [Test]
    public void GivenBasketRepository_WhenAnalyzingLocation_ThenShouldBeInDomainLayer()
    {
        Interfaces()
            .That()
            .HaveNameEndingWith("Repository")
            .And()
            .ResideInNamespaceMatching(DomainNamespace)
            .Should()
            .HaveNameStartingWith("I")
            .AndShould()
            .BePublic()
            .Because("Repository interfaces should be public and start with 'I'.")
            .Check(Architecture);
    }

    [Test]
    public void GivenBasketDomainExceptions_WhenCheckingConventions_ThenShouldFollowStandardRules()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{DomainNamespace}.{nameof(Exception)}s")
            .And()
            .HaveNameEndingWith(nameof(Exception))
            .Should()
            .BePublic()
            .AndShould()
            .BeSealed()
            .AndShould()
            .BeAssignableTo(typeof(Exception))
            .Because(
                "Domain exceptions should be public, sealed, and derive from System.Exception."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenBasketDomain_WhenCheckingAggregateRoots_ThenShouldImplementIAggregateRoot()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{DomainNamespace}.AggregatesModel.*Aggregate")
            .And()
            .HaveNameMatching($"^({nameof(CustomerBasket)}|{nameof(CustomerWishlist)})$")
            .Should()
            .ImplementInterface(typeof(IAggregateRoot))
            .Because(
                "Aggregate roots must implement IAggregateRoot to opt into repository and soft-delete rules."
            )
            .Check(Architecture);
    }

    [Test]
    [Arguments($"{nameof(Microsoft)}.*")]
    [Arguments($"{nameof(System)}.*")]
    [Arguments($"{nameof(Mediator)}")]
    public void GivenBasketDomain_WhenCheckingDependencies_ThenShouldBeIsolated(
        string namespacePattern
    )
    {
        Types()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .Should()
            .NotDependOnAny(
                Types()
                    .That()
                    .ResideInNamespaceMatching(namespacePattern)
                    .And()
                    .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
            )
            .Because(
                $"""
                The domain layer ({DomainNamespace}) must stay free of application, infrastructure, UI, and framework dependencies.
                It may depend only on itself, .NET base libraries, and approved shared kernels.
                """
            )
            .Check(Architecture);
    }
}
