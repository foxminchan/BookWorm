using ArchUnitNET.TUnit;
using BookWorm.ArchTests.Abstractions;
using BookWorm.Contracts;
using Dekaf.SchemaRegistry.Avro.Poco;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace BookWorm.ArchTests.Features;

public sealed class IntegrationEventHandlerTests : ArchUnitBaseTest
{
    private const string IntegrationEventHandlerNamespace =
        $"{nameof(BookWorm)}.*.IntegrationEvents.EventHandlers";

    private const string IntegrationEventNamespace = $"{nameof(BookWorm)}.Contracts";

    [Test]
    public void GivenIntegrationEventHandlers_WhenCheckingModifiers_ThenShouldBeSealed()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(IntegrationEventHandlerNamespace)
            .And()
            .HaveNameEndingWith("Handler")
            .Should()
            .BeSealed()
            .Because("Integration event handlers should be sealed to prevent inheritance.")
            .Check(Architecture);
    }

    [Test]
    public void GivenIntegrationEventHandlers_WhenCheckingNaming_ThenShouldEndWithHandler()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(IntegrationEventHandlerNamespace)
            .And()
            .DoNotHaveNameEndingWith("Definition")
            .Should()
            .HaveNameEndingWith("Handler")
            .Because(
                "Integration event handler classes should follow the naming convention of ending with 'Handler'."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenIntegrationEvents_WhenCheckingModifiers_ThenShouldBeRecords()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(IntegrationEventNamespace)
            .And()
            .HaveNameEndingWith("IntegrationEvent")
            .Should()
            .BeRecord()
            .Because(
                "Integration events should be records to ensure immutability and value-based equality."
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenIntegrationEvents_WhenCheckingInheritance_ThenShouldImplementIIntegrationEvent()
    {
        Classes()
            .That()
            .ResideInNamespaceMatching(IntegrationEventNamespace)
            .And()
            .HaveNameEndingWith("IntegrationEvent")
            .Should()
            .ImplementInterface(typeof(IIntegrationEvent))
            .Because(
                $"""
                Integration events must implement {nameof(IIntegrationEvent)}
                to satisfy the messaging contract.
                """
            )
            .Check(Architecture);
    }

    [Test]
    public void GivenIntegrationMessages_WhenCheckingLocation_ThenShouldResideOnlyInContractsAssembly()
    {
        Classes()
            .That()
            .ImplementInterface(typeof(IIntegrationEvent))
            .Should()
            .ResideInAssembly(ContractsAssembly)
            .Because(
                "All integration events and commands should be centralized in BookWorm.Contracts."
            )
            .Check(Architecture);
    }

    [Test]
    public async Task GivenIntegrationMessages_WhenCheckingAttributes_ThenShouldDeclareAvroRecordAndOwner()
    {
        var contractTypes = ContractsAssembly
            .GetTypes()
            .Where(t => typeof(IIntegrationEvent).IsAssignableFrom(t) && !t.IsInterface)
            .ToArray();

        await Assert.That(contractTypes).IsNotEmpty();

        foreach (var contractType in contractTypes)
        {
            await Assert
                .That(contractType.IsDefined(typeof(AvroRecordAttribute), false))
                .IsTrue()
                .Because($"{contractType.Name} must be decorated with [AvroRecord].");

            await Assert
                .That(contractType.IsDefined(typeof(IntegrationMessageOwnerAttribute), false))
                .IsTrue()
                .Because($"{contractType.Name} must be decorated with [IntegrationMessageOwner].");
        }
    }
}
