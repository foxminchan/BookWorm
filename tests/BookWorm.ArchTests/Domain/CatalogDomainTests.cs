using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.Catalog.Domain.AggregatesModel.AuthorAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.BookAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.CategoryAggregate;
using BookWorm.Catalog.Domain.AggregatesModel.PublisherAggregate;
using BookWorm.SharedKernel.SeedWork;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class CatalogDomainTests : ArchUnitBaseTest
{
    private const string DomainNamespace =
        $"{nameof(BookWorm)}.{nameof(Catalog)}.{nameof(Domain)}.*";

    [Test]
    public void GivenCatalogDomain_WhenCheckingClasses_ThenShouldBeSealed()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .And()
            .AreNotNested()
            .Should()
            .BeSealed()
            .Because("Domain classes should be sealed to prevent subclassing.")
            .Check(Architecture);
    }

    [Test]
    public void GivenCatalogDomain_WhenCheckingClasses_ThenShouldBePublicOrInternal()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .And()
            .AreNotNested()
            .Should()
            .BePublic()
            .OrShould()
            .BeInternal()
            .Because(
                "Classes in the domain layer should be public or internal to control access from other layers."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenCatalogRepository_WhenAnalyzingLocation_ThenShouldBeInDomainLayer()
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
    public void GivenCatalogDomainExceptions_WhenCheckingConventions_ThenShouldFollowStandardRules()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{nameof(BookWorm)}.{nameof(Catalog)}.Domain.Exceptions")
            .And()
            .HaveNameEndingWith(nameof(Exception))
            .Should()
            .BeSealed()
            .AndShould()
            .BeAssignableTo(typeof(Exception))
            .Because("Domain exceptions should be sealed and derive from System.Exception.")
            .Check(Architecture);
    }

    [Test]
    [Arguments($"{nameof(BookWorm)}.*.Infrastructure")]
    [Arguments($"{nameof(Microsoft)}.*")]
    [Arguments($"{nameof(System)}.*")]
    [Arguments($"{nameof(Mediator)}")]
    public void GivenCatalogDomain_WhenCheckingDependencies_ThenShouldBeIsolated(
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

    [Test]
    public void GivenCatalogDomain_WhenCheckingAggregateRoots_ThenShouldImplementIAggregateRoot()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(DomainNamespace)
            .And()
            .HaveNameMatching(
                $"^({nameof(Book)}|{nameof(Author)}|{nameof(Category)}|{nameof(Publisher)})$"
            )
            .Should()
            .ImplementInterface(typeof(IAggregateRoot))
            .Because(
                "Aggregate roots must implement IAggregateRoot to opt into repository and soft-delete rules."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenCatalogDomain_WhenCheckingDomainEvents_ThenShouldFollowNamingConventionsAndBeSealed()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{nameof(BookWorm)}.{nameof(Catalog)}.Domain.Events")
            .Should()
            .BeSealed()
            .AndShould()
            .HaveNameEndingWith("Event")
            .AndShould()
            .BeAssignableTo(typeof(DomainEvent))
            .Because(
                "Domain events should be sealed, follow the naming convention of ending with 'Event', and inherit from DomainEvent."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenCatalogDomain_WhenCheckingSpecifications_ThenShouldBeInDomainLayer()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching($"{DomainNamespace}.Specifications")
            .And()
            .AreNotAbstract()
            .Should()
            .BeSealed()
            .Because("Concrete specifications should be sealed to prevent subclassing.")
            .Check(Architecture);
    }
}
