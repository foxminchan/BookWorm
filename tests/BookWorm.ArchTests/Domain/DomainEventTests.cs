using System.Reflection;
using System.Runtime.CompilerServices;
using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.SharedKernel.SeedWork;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class DomainEventTests : ArchUnitBaseTest
{
    [Test]
    public async Task GivenDomainEvents_WhenCheckingProperties_ThenShouldBeImmutable()
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(DomainEvent))
            .And()
            .DoNotHaveName(nameof(DomainEvent))
            .Should()
            .BeSealed()
            .Because(
                "Domain events should be immutable to ensure they represent a fact that has occurred and cannot be changed."
            )
            .Check(Architecture);

        var eventTypes = new[]
        {
            BasketAssembly,
            CatalogAssembly,
            ChatAssembly,
            FinanceAssembly,
            NotificationAssembly,
            OrderingAssembly,
            RatingAssembly,
        }
            .SelectMany(a => a.GetTypes())
            .Where(t => typeof(DomainEvent).IsAssignableFrom(t) && !t.IsAbstract);

        foreach (var eventType in eventTypes)
        {
            foreach (
                var prop in eventType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            )
            {
                if (prop.SetMethod is not { IsPublic: true } setter)
                {
                    continue;
                }

                var isInitOnly = setter
                    .ReturnParameter.GetRequiredCustomModifiers()
                    .Contains(typeof(IsExternalInit));
                await Assert
                    .That(isInitOnly)
                    .IsTrue()
                    .Because($"{eventType.Name}.{prop.Name} must be init-only or read-only.");
            }
        }
    }

    [Test]
    public void GivenDomainEvents_WhenCheckingNaming_ThenShouldEndWithEvent()
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(DomainEvent))
            .Should()
            .HaveNameEndingWith("Event")
            .OrShould()
            .HaveNameEndingWith(nameof(DomainEvent))
            .Because(
                "Domain events should follow the naming convention to clearly identify their purpose."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenDomainEvents_WhenCheckingDependencies_ThenShouldNotDependOnInfrastructure()
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(DomainEvent))
            .Should()
            .NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"{nameof(BookWorm)}.*.Infrastructure")
            )
            .AndShould()
            .NotDependOnAny(
                Types().That().ResideInNamespaceMatching($"{nameof(BookWorm)}.*.Features")
            )
            .Because(
                "Domain events should only depend on domain concepts and not on infrastructure or application concerns."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenDomainEvents_WhenCheckingInheritance_ThenShouldInheritFromDomainEvent()
    {
        Classes()
            .That()
            .HaveNameEndingWith("Event")
            .And()
            .DoNotHaveName(nameof(DomainEvent))
            .And()
            .DoNotHaveNameEndingWith("IntegrationEvent")
            .And()
            .DoNotHaveName("IIntegrationEvent")
            .Should()
            .BeAssignableTo(typeof(DomainEvent))
            .Because(
                "All domain events should inherit from the base DomainEvent class to ensure consistent behavior."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenDomainEvents_WhenCheckingModifiers_ThenShouldNotBeAbstract()
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(DomainEvent))
            .And()
            .DoNotHaveName(nameof(DomainEvent))
            .Should()
            .NotBeAbstract()
            .Because(
                "Concrete domain events should not be abstract as they represent specific business events."
            )
            .Check(Architecture);
    }

    [Test]
    [Arguments($"{nameof(BookWorm)}.*.Infrastructure")]
    [Arguments($"{nameof(Microsoft)}.*")]
    [Arguments($"{nameof(System)}.*")]
    public void GivenDomainEvents_WhenCheckingLayerIsolation_ThenShouldNotDependOnHigherLayers(
        string namespacePattern
    )
    {
        Classes()
            .That()
            .AreAssignableTo(typeof(DomainEvent))
            .Should()
            .NotDependOnAny(
                Types()
                    .That()
                    .ResideInNamespaceMatching(namespacePattern)
                    .And()
                    .DoNotResideInNamespaceMatching("Microsoft.CodeCoverage.*")
            )
            .Because(
                $"Domain events should not depend on higher architectural layers like {namespacePattern}."
            )
            .Check(Architecture);
    }
}
