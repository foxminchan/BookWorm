using System.Runtime.CompilerServices;
using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.SharedKernel.SeedWork;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Domain;

public sealed class ValueObjectTests : ArchUnitBaseTest
{
    [Test]
    public async Task GivenArchitecture_WhenSearchingForValueObjects_ThenShouldFindConcreteImplementations()
    {
        var valueObjects = Types()
            .That()
            .ImplementInterface(typeof(IValueObject))
            .And()
            .DoNotHaveName(nameof(IValueObject))
            .GetObjects(Architecture);

        await Assert
            .That(valueObjects.Any())
            .IsTrue()
            .Because(
                "Should find at least one concrete IValueObject implementation in the architecture"
            );
    }

    [Test]
    public async Task GivenValueObjects_WhenCheckingStructure_ThenShouldBeReadOnlyStructs()
    {
        var valueObjectTypes = new[]
        {
            CatalogAssembly,
            ChatAssembly,
            FinanceAssembly,
            OrderingAssembly,
        }
            .SelectMany(a => a.GetTypes())
            .Where(t => typeof(IValueObject).IsAssignableFrom(t) && !t.IsInterface)
            .ToArray();

        await Assert.That(valueObjectTypes).IsNotEmpty();

        foreach (var type in valueObjectTypes)
        {
            await Assert
                .That(type.IsValueType)
                .IsTrue()
                .Because($"{type.Name} should be a readonly record struct.");
            await Assert
                .That(type.IsDefined(typeof(IsReadOnlyAttribute), false))
                .IsTrue()
                .Because($"{type.Name} should be declared as a readonly struct.");
        }
    }

    [Test]
    public void GivenValueObjects_WhenCheckingNaming_ThenShouldFollowConventions()
    {
        Types()
            .That()
            .ImplementInterface(typeof(IValueObject))
            .And()
            .DoNotHaveName(nameof(IValueObject))
            .Should()
            .NotHaveNameEndingWith(nameof(Entity))
            .AndShould()
            .NotHaveNameEndingWith("Service")
            .Because(
                "Value objects should have names that clearly distinguish them from entities and services"
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenValueObjects_WhenCheckingDependencies_ThenShouldNotDependOnEntities()
    {
        Types()
            .That()
            .ImplementInterface(typeof(IValueObject))
            .And()
            .DoNotHaveName(nameof(IValueObject))
            .Should()
            .NotDependOnAny(Classes().That().AreAssignableTo(typeof(Entity)))
            .Because(
                "Value objects should not depend on entities to maintain proper domain boundaries."
            )
            .Check(Architecture);
    }
}
